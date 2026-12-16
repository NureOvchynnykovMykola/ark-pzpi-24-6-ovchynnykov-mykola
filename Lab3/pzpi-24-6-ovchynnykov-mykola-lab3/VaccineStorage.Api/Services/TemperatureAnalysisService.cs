using Microsoft.EntityFrameworkCore;
using VaccineStorage.Api.Data;
using VaccineStorage.Api.Models;

namespace VaccineStorage.Api.Services;

/// <summary>
/// Аналіз температурних вимірювань та виявлення порушень.
/// </summary>
public class TemperatureAnalysisService
{
    private readonly VaccineDbContext _db;

    public TemperatureAnalysisService(VaccineDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Отримання калібрувальної поправки зонда на момент вимірювання.
    /// </summary>
    private async Task<decimal> GetOffsetAsync(
        int deviceId, short channel, DateTime recordedAt)
    {
        var offset = await _db.Probes
            .Where(p => p.DeviceId == deviceId &&
                        p.Channel == channel)
            .SelectMany(p => p.Calibrations)
            .Where(c => c.CalibratedAt <= recordedAt)
            .OrderByDescending(c => c.CalibratedAt)
            .ThenByDescending(c => c.CalibrationId)
            .Select(c => (decimal?)c.OffsetC)
            .FirstOrDefaultAsync();

        return offset ?? 0m;
    }

    /// <summary>
    /// Отримання температурних показників з урахуванням калібрувальних поправок.
    /// </summary>
    private async Task<decimal[]> GetTemperaturesAsync(
        Measurement measurement)
    {
        var temperatures = new List<decimal>();

        if (measurement.Probe1C.HasValue)
        {
            var offset = await GetOffsetAsync(
                measurement.DeviceId, 1,
                measurement.RecordedAt);

            temperatures.Add(
                measurement.Probe1C.Value + offset);
        }

        if (measurement.Probe2C.HasValue)
        {
            var offset = await GetOffsetAsync(
                measurement.DeviceId, 2,
                measurement.RecordedAt);

            temperatures.Add(
                measurement.Probe2C.Value + offset);
        }

        return temperatures.ToArray();
    }

    /// <summary>
    /// Перевірка виходу температури за допустимі межі.
    /// </summary>
    private static bool IsOutsideRange(
        decimal[] temperatures, VaccineBatch batch)
    {
        return temperatures.Any(t =>
            t < batch.MinTempC ||
            t > batch.MaxTempC);
    }

    /// <summary>
    /// Аналіз вимірювання та автоматична реєстрація температурних інцидентів.
    /// </summary>
    public async Task AnalyzeAsync(Measurement measurement)
    {
        var device = await _db.Devices
            .FindAsync(measurement.DeviceId);

        if (device?.ContainerId is not int containerId)
            return;

        var recordedAt = measurement.RecordedAt;

        // Отримання партій, які перебували в контейнері на момент вимірювання.
        var assignments = await _db.BatchContainerAssignments
            .Include(a => a.Batch)
            .Where(a =>
                a.ContainerId == containerId &&
                a.AssignedAt <= recordedAt &&
                (a.RemovedAt == null ||
                 a.RemovedAt > recordedAt))
            .ToListAsync();

        var temperatures =
            await GetTemperaturesAsync(measurement);

        await CheckProbeFaultAsync(
            measurement, containerId, temperatures);

        if (temperatures.Length == 0)
        {
            await _db.SaveChangesAsync();
            return;
        }

        foreach (var assignment in assignments)
        {
            var batch = assignment.Batch;

            // Пошук незавершеного температурного порушення.
            var incident = await _db.Incidents
                .Where(i =>
                    i.BatchId == batch.BatchId &&
                    i.ContainerId == containerId &&
                    i.Type == "Excursion" &&
                    i.Status != "Closed" &&
                    i.EndedAt == null &&
                    i.StartedAt <= recordedAt)
                .OrderByDescending(i => i.StartedAt)
                .FirstOrDefaultAsync();

            // Температура повернулася до норми.
            if (!IsOutsideRange(temperatures, batch))
            {
                if (incident != null)
                {
                    incident.EndedAt = recordedAt;

                    incident.DurationMinutes = (int)
                        (recordedAt - incident.StartedAt)
                        .TotalMinutes;
                }

                continue;
            }

            var startedAt = recordedAt;
            var minTemp = temperatures.Min();
            var maxTemp = temperatures.Max();

            // Отримання попередніх вимірювань.
            var history = await _db.Measurements
                .AsNoTracking()
                .Where(m =>
                    m.DeviceId == measurement.DeviceId &&
                    m.RecordedAt >= assignment.AssignedAt &&
                    m.RecordedAt < recordedAt)
                .OrderByDescending(m => m.RecordedAt)
                .ThenByDescending(m => m.SeqNo)
                .ToListAsync();

            foreach (var previous in history)
            {
                // Пропуск у даних перериває підтверджений період безперервного порушення.
                if ((startedAt - previous.RecordedAt)
                    .TotalMinutes > 2)
                    break;

                var previousTemperatures =
                    await GetTemperaturesAsync(previous);

                if (previousTemperatures.Length == 0 ||
                    !IsOutsideRange(previousTemperatures, batch))
                    break;

                startedAt = previous.RecordedAt;

                minTemp = Math.Min(
                    minTemp, previousTemperatures.Min());

                maxTemp = Math.Max(
                    maxTemp, previousTemperatures.Max());
            }

            var duration = Math.Round(
                (recordedAt - startedAt).TotalMinutes, 6);

            // Допустиму тривалість ще не перевищено.
            if (incident == null &&
                duration <= batch.MaxExcursionMinutes)
                continue;

            if (incident == null)
            {
                // Створення нового інциденту.
                incident = new Incident
                {
                    BatchId = batch.BatchId,
                    ContainerId = containerId,
                    Type = "Excursion",
                    Status = "Open",
                    StartedAt = startedAt,
                    MinTempC = minTemp,
                    MaxTempC = maxTemp,
                    DurationMinutes = (int)duration,
                    CreatedAt = DateTime.UtcNow
                };

                _db.Incidents.Add(incident);
            }
            else
            {
                // Оновлення наявного інциденту.
                incident.MinTempC = Math.Min(
                    incident.MinTempC ?? minTemp, minTemp);

                incident.MaxTempC = Math.Max(
                    incident.MaxTempC ?? maxTemp, maxTemp);

                incident.DurationMinutes = Math.Max(
                    incident.DurationMinutes ?? 0,
                    (int)(recordedAt - incident.StartedAt)
                    .TotalMinutes);
            }
        }

        await _db.SaveChangesAsync();
    }

    /// <summary>
    /// Розрахунок середньої кінетичної температури.
    /// </summary>
    public static double? CalculateMkt(
        IEnumerable<decimal> temperatures)
    {
        const double activationEnergy = 83144.0;
        const double gasConstant = 8.314;

        var values = temperatures
            .Select(t => (double)t + 273.15)
            .ToArray();

        if (values.Length == 0 || values.Any(t => t <= 0))
            return null;

        var average = values.Average(t =>
            Math.Exp(-activationEnergy / (gasConstant * t)));

        if (average <= 0)
            return null;

        var mkt = -activationEnergy /
            (gasConstant * Math.Log(average));

        return Math.Round(mkt - 273.15, 2);
    }

    /// <summary>
    /// Отримання середньої кінетичної температури партії.
    /// </summary>
    public async Task<double?> GetBatchMktAsync(int batchId)
    {
        var assignments = await _db.BatchContainerAssignments
            .Where(a => a.BatchId == batchId)
            .ToListAsync();

        var temperatures = new List<decimal>();

        foreach (var assignment in assignments)
        {
            var measurements = await _db.Measurements
                .Where(m =>
                    m.Device.ContainerId == assignment.ContainerId &&
                    m.RecordedAt >= assignment.AssignedAt &&
                    (assignment.RemovedAt == null ||
                     m.RecordedAt < assignment.RemovedAt))
                .OrderBy(m => m.RecordedAt)
                .ToListAsync();

            foreach (var measurement in measurements)
            {
                var corrected =
                    await GetTemperaturesAsync(measurement);

                if (corrected.Length > 0)
                    temperatures.Add(corrected.Max());
            }
        }

        return CalculateMkt(temperatures);
    }

    private async Task CheckProbeFaultAsync(
    Measurement measurement, int containerId,
    decimal[] temperatures)
    {
        const decimal maxDifference = 2m;

        var hasFault =
            temperatures.Length < 2 ||
            temperatures.Any(t => t < -55m || t > 125m) ||
            (temperatures.Length == 2 &&
             Math.Abs(temperatures[0] - temperatures[1])
                 > maxDifference);

        var incident = await _db.Incidents
            .Where(i =>
                i.ContainerId == containerId &&
                i.Type == "ProbeFault" &&
                i.Status != "Closed" &&
                i.EndedAt == null)
            .OrderByDescending(i => i.StartedAt)
            .FirstOrDefaultAsync();

        if (incident != null &&
            measurement.RecordedAt < incident.StartedAt)
            return;

        if (hasFault && incident == null)
        {
            _db.Incidents.Add(new Incident
            {
                ContainerId = containerId,
                Type = "ProbeFault",
                Status = "Open",
                StartedAt = measurement.RecordedAt,
                CreatedAt = DateTime.UtcNow
            });
        }
        else if (!hasFault && incident != null)
        {
            incident.EndedAt = measurement.RecordedAt;
            incident.DurationMinutes = (int)
                (measurement.RecordedAt - incident.StartedAt)
                .TotalMinutes;
        }
    }
}