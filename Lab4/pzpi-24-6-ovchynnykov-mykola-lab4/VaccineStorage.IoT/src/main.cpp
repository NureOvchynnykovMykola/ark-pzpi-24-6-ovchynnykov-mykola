#include <Arduino.h>
#include <OneWire.h>
#include <DallasTemperature.h>
#include <Wire.h>
#include <RTClib.h>
#include <WiFi.h>
#include <HTTPClient.h>
#include <time.h>
#include <ArduinoJson.h>
#include <LittleFS.h>
#include <Preferences.h>

#if __has_include("secrets.h")
#include "secrets.h"
#else
#define API_TOKEN ""
#endif

#define TEMP_PIN 4
#define DOOR_PIN 27

const char* API_URL =
    "http://host.wokwi.internal:5017/api/devices/1/measurements";

unsigned long MEASUREMENT_INTERVAL = 60000;

String wifiSsid = "Wokwi-GUEST";
String wifiPassword = "";

String serialInput = "";

OneWire oneWire(TEMP_PIN);
DallasTemperature sensors(&oneWire);
RTC_DS1307 rtc;

bool rtcAvailable = false;
bool timeSynchronized = false;

long seqNo = 1;
bool sequenceReady = false;

const char* QUEUE_FILE = "/measurements.jsonl";

bool storageAvailable = false;

Preferences preferences;

bool settingsAvailable = false;

const char* DOOR_API_URL =
    "http://host.wokwi.internal:5017/api/devices/1/door-events";

bool previousDoorOpen = false;
bool serverAvailable = false;

long activeDoorSeqNo = 0;
long lastDoorSeqNo = 0;

// Wi-Fi connection
bool connectWiFi() {
    Serial.println("Connecting to Wi-Fi...");

    WiFi.mode(WIFI_STA);
    WiFi.begin(
        wifiSsid.c_str(),
        wifiPassword.c_str(),
        wifiSsid == "Wokwi-GUEST" ? 6 : 0
    );

    unsigned long startedAt = millis();

    while (WiFi.status() != WL_CONNECTED) {
        if (millis() - startedAt >= 10000) {
            Serial.println("Wi-Fi connection failed");
            return false;
        }

        delay(250);
    }

    Serial.println("Wi-Fi connected");
    Serial.println(WiFi.localIP());

    return true;
}

// Synchronize RTC with UTC time
bool syncRtcToUtc() {
    if (!rtcAvailable) {
        return false;
    }

    configTime(0, 0, "pool.ntp.org", "time.google.com");

    struct tm timeInfo;

    if (!getLocalTime(&timeInfo, 15000)) {
        Serial.println("Time synchronization failed");
        return false;
    }

    rtc.adjust(DateTime(
        timeInfo.tm_year + 1900,
        timeInfo.tm_mon + 1,
        timeInfo.tm_mday,
        timeInfo.tm_hour,
        timeInfo.tm_min,
        timeInfo.tm_sec
    ));

    Serial.println("RTC synchronized with UTC");

    return true;
}

// Convert temperature to JSON value
String temperatureToJson(float temperature) {
    if (temperature == DEVICE_DISCONNECTED_C ||
        !isfinite(temperature)) {
        return "null";
    }

    return String(temperature, 2);
}

// Send measurement to REST API
bool sendMeasurement(const String& payload) {
    if (WiFi.status() != WL_CONNECTED ||
        strlen(API_TOKEN) == 0) {

        serverAvailable = false;
        return false;
    }

    JsonDocument doc;

    if (deserializeJson(doc, payload)) {
        Serial.println("Invalid JSON");
        return false;
    }

    bool isDoorOpen =
        doc["openedAt"].is<const char*>();

    bool isDoorClose =
        !isDoorOpen &&
        doc["closedAt"].is<const char*>();

    String url = API_URL;
    String requestBody = payload;

    if (isDoorOpen) {
        url = DOOR_API_URL;
    }

    if (isDoorClose) {
        long eventSeqNo = doc["seqNo"].as<long>();

        url = String(DOOR_API_URL) +
              "/" + String(eventSeqNo) + "/close";

        requestBody = "{\"closedAt\":\"" +
            String(doc["closedAt"].as<const char*>()) +
            "\"}";
    }

    WiFiClient client;
    HTTPClient http;

    http.begin(client, url);
    http.setConnectTimeout(10000);
    http.setTimeout(20000);

    http.addHeader("Content-Type", "application/json");

    http.addHeader(
        "Authorization",
        String("Bearer ") + API_TOKEN
    );

    int statusCode;

    if (isDoorClose) {
        Serial.println("Sending PATCH door close");
        statusCode = http.PATCH(requestBody);
    } else {
        Serial.println("Sending POST request");
        statusCode = http.POST(requestBody);
    }

    Serial.print("Server response: ");
    Serial.println(statusCode);

    bool accepted = isDoorClose
        ? statusCode == 200
        : statusCode == 201;

    if (statusCode == 409) {
        String response = http.getString();

        if (isDoorOpen) {
            accepted = response.indexOf(
                "Подія з таким номером вже існує."
            ) >= 0;
        } else if (isDoorClose) {
            accepted = response.indexOf(
                "Час закривання вже зафіксовано."
            ) >= 0;
        } else {
            accepted = response.indexOf(
                "Вимірювання з таким номером вже існує."
            ) >= 0;
        }
    }

    serverAvailable = accepted;

    if (accepted) {
        Serial.println("Record saved successfully");
    } else {
        Serial.println("Record sending failed");
    }

    http.end();

    return accepted;
}

bool syncSequenceNumber() {
    if (WiFi.status() != WL_CONNECTED) {
        return false;
    }

    WiFiClient client;
    HTTPClient http;

    http.begin(client, String(API_URL) + "/latest");
    http.setTimeout(20000);

    http.addHeader(
        "Authorization",
        String("Bearer ") + API_TOKEN
    );

    int statusCode = http.GET();

    if (statusCode == 200) {
        JsonDocument doc;

        DeserializationError error =
            deserializeJson(doc, http.getString());

        if (error || !doc["seqNo"].is<long>()) {
            Serial.println("Invalid server response");
            http.end();
            return false;
        }

        long serverNext = doc["seqNo"].as<long>() + 1;

        if (serverNext > seqNo) {
            seqNo = serverNext;
        }
    } else if (statusCode != 404) {
        Serial.print("Sequence synchronization failed: ");
        Serial.println(statusCode);

        http.end();
        return false;
    }

    http.end();

    Serial.print("Next sequence number: ");
    Serial.println(seqNo);

    return true;
}

bool saveMeasurement(const String& payload) {
    if (!storageAvailable) {
        return false;
    }

    File file = LittleFS.open(QUEUE_FILE, FILE_APPEND);

    if (!file) {
        Serial.println("Failed to open measurement queue");
        return false;
    }

    String line = payload + "\n";

    size_t written = file.print(line);

    file.close();

    if (written != line.length()) {
        Serial.println("Storage write failed");
        return false;
    }

    Serial.println("Measurement saved locally");

    return true;
}

bool restoreLocalSequence() {
    settingsAvailable = preferences.begin("vaccine", false);

    bool found = false;

    if (settingsAvailable) {
        lastDoorSeqNo =
            preferences.getLong("lastDoorSeq", 0);

        activeDoorSeqNo =
            preferences.getLong("activeDoorSeq", 0);

        previousDoorOpen = activeDoorSeqNo > 0;

        if (preferences.isKey("nextSeq")) {
            seqNo = preferences.getLong("nextSeq", 1);
            found = true;
        }
    }

    if (storageAvailable &&
        LittleFS.exists(QUEUE_FILE)) {

        File file = LittleFS.open(QUEUE_FILE, FILE_READ);

        if (file) {
            while (file.available()) {
                String line = file.readStringUntil('\n');
                JsonDocument doc;

                if (deserializeJson(doc, line)) {
                    continue;
                }

                if (!doc["seqNo"].is<long>()) {
                    continue;
                }

                long number = doc["seqNo"].as<long>();

                if (doc["openedAt"].is<const char*>() ||
                    doc["closedAt"].is<const char*>()) {

                    if (number > lastDoorSeqNo) {
                        lastDoorSeqNo = number;
                    }

                } else {
                    if (number >= seqNo) {
                        seqNo = number + 1;
                    }

                    found = true;
                }
            }

            file.close();
        }
    }

    return found;
}

void flushQueue() {
    if (!storageAvailable ||
        !LittleFS.exists(QUEUE_FILE)) {
        return;
    }

    File file = LittleFS.open(QUEUE_FILE, FILE_READ);

    if (!file) {
        return;
    }

    bool allSent = true;

    while (file.available()) {
        String payload = file.readStringUntil('\n');
        payload.trim();

        if (payload.isEmpty()) {
            continue;
        }

        if (!sendMeasurement(payload)) {
            allSent = false;
            break;
        }
    }

    file.close();

    if (allSent) {
        if (LittleFS.remove(QUEUE_FILE)) {
            Serial.println("Measurement queue cleared");
        }
    } else {
        Serial.println("Queue retained for next attempt");
    }
}

void monitorDoor() {
    if (!timeSynchronized) {
        return;
    }

    bool doorOpen = digitalRead(DOOR_PIN) == HIGH;

    if (doorOpen == previousDoorOpen) {
        return;
    }

    String currentTime = rtc.now().timestamp() + "Z";

    String payload;

    // Door opening
    if (doorOpen) {
        long newSeqNo = (long)rtc.now().unixtime();

        if (newSeqNo <= lastDoorSeqNo) {
            newSeqNo = lastDoorSeqNo + 1;
        }

        payload = "{\"seqNo\":" + String(newSeqNo);
        payload += ",\"openedAt\":\"" + currentTime + "\"";
        payload += ",\"closedAt\":null}";

        if (!saveMeasurement(payload)) {
            return;
        }

        activeDoorSeqNo = newSeqNo;
        lastDoorSeqNo = newSeqNo;

        Serial.println("Door opened: " + currentTime);

    // Door closing
    } else {
        if (activeDoorSeqNo == 0) {
            previousDoorOpen = false;
            return;
        }

        payload = "{\"seqNo\":" + String(activeDoorSeqNo);
        payload += ",\"closedAt\":\"" + currentTime + "\"}";

        if (!saveMeasurement(payload)) {
            return;
        }

        activeDoorSeqNo = 0;

        Serial.println("Door closed: " + currentTime);
    }

    previousDoorOpen = doorOpen;

    if (settingsAvailable) {
        preferences.putLong(
            "lastDoorSeq",
            lastDoorSeqNo
        );

        preferences.putLong(
            "activeDoorSeq",
            activeDoorSeqNo
        );
    }

    Serial.println(payload);

    if (serverAvailable &&
        WiFi.status() == WL_CONNECTED) {
        flushQueue();
    }
}

void loadSettings() {
    if (!settingsAvailable) {
        return;
    }

    wifiSsid = preferences.getString(
        "wifiSsid", "Wokwi-GUEST"
    );

    wifiPassword = preferences.getString(
        "wifiPass", ""
    );

    MEASUREMENT_INTERVAL = preferences.getULong(
        "interval", 60000
    );
}

void processCommand(String command) {
    command.trim();

    if (command == "status") {
        Serial.println("--- Device settings ---");

        Serial.println("Wi-Fi: " + wifiSsid);

        Serial.print("Connected: ");
        Serial.println(
            WiFi.status() == WL_CONNECTED
            ? "YES" : "NO"
        );

        Serial.print("Interval (seconds): ");
        Serial.println(MEASUREMENT_INTERVAL / 1000);

        Serial.print("Next sequence number: ");
        Serial.println(seqNo);

        return;
    }

    if (command == "reboot") {
        Serial.println("Rebooting device...");
        delay(200);
        ESP.restart();
        return;
    }

    if (!settingsAvailable) {
        Serial.println("Settings storage unavailable");
        return;
    }

    if (command.startsWith("interval ")) {
        long seconds = command.substring(9).toInt();

        if (seconds < 5 || seconds > 3600) {
            Serial.println("Invalid interval");
            return;
        }

        MEASUREMENT_INTERVAL = seconds * 1000UL;

        preferences.putULong(
            "interval",
            MEASUREMENT_INTERVAL
        );

        Serial.println("Measurement interval updated");

    } else if (command.startsWith("wifi ")) {
        String config = command.substring(5);
        int separator = config.indexOf('|');

        if (separator <= 0) {
            Serial.println("Usage: wifi SSID|password");
            return;
        }

        wifiSsid = config.substring(0, separator);
        wifiPassword = config.substring(separator + 1);

        preferences.putString("wifiSsid", wifiSsid);
        preferences.putString("wifiPass", wifiPassword);

        Serial.println("Wi-Fi settings saved");
        Serial.println("Use reboot to apply");

    } else if (command == "reset") {
        preferences.remove("wifiSsid");
        preferences.remove("wifiPass");
        preferences.remove("interval");

        Serial.println("Default settings restored");
        Serial.println("Rebooting device...");

        delay(200);
        ESP.restart();

    } else {
        Serial.println("Unknown command");
        Serial.println(
            "Available: status, interval, wifi, reboot, reset"
        );
    }
}

void handleSerialCommands() {
    while (Serial.available()) {
        char character = Serial.read();

        if (character == '\n' || character == '\r') {
            if (!serialInput.isEmpty()) {
                processCommand(serialInput);
                serialInput = "";
            }
        } else if (serialInput.length() < 160) {
            serialInput += character;
        }
    }
}

void setup() {
    Serial.begin(115200);

    storageAvailable = LittleFS.begin(true);

    if (storageAvailable) {
        Serial.println("LittleFS initialized");

        Serial.print("Storage capacity: ");
        Serial.println(LittleFS.totalBytes());
    } else {
        Serial.println("LittleFS initialization failed");
    }

    sequenceReady = restoreLocalSequence();

    loadSettings();

    pinMode(DOOR_PIN, INPUT_PULLUP);

    sensors.begin();

    Wire.begin(21, 22);
    rtcAvailable = rtc.begin();

    Serial.println("VaccineStorage IoT");

    Serial.print("Temperature sensors found: ");
    Serial.println(sensors.getDeviceCount());

    if (rtcAvailable) {
        Serial.println("RTC initialized");
    }

    if (connectWiFi()) {
        timeSynchronized = syncRtcToUtc();

        sequenceReady =
            syncSequenceNumber() || sequenceReady;
    }
}

void loop() {
    handleSerialCommands();

    if (WiFi.status() != WL_CONNECTED) {
        connectWiFi();
    }
    if (!sequenceReady) {
    sequenceReady = syncSequenceNumber();

        if (!sequenceReady) {
            delay(5000);
            return;
        }
    }

    monitorDoor();
    
    sensors.requestTemperatures();

    float probe1 = sensors.getTempCByIndex(0);
    float probe2 = sensors.getTempCByIndex(1);

    bool doorOpen = digitalRead(DOOR_PIN) == HIGH;

    if (!timeSynchronized) {
        Serial.println("UTC time unavailable. Waiting...");
        timeSynchronized = syncRtcToUtc();

        delay(5000);
        return;
    }

    String recordedAt = rtc.now().timestamp() + "Z";

    String payload = "{";

    payload += "\"seqNo\":" + String(seqNo);
    payload += ",\"recordedAt\":\"" + recordedAt + "\"";
    payload += ",\"probe1C\":" + temperatureToJson(probe1);
    payload += ",\"probe2C\":" + temperatureToJson(probe2);
    payload += ",\"doorOpen\":";
    payload += doorOpen ? "true" : "false";

    payload += "}";

    Serial.println("------------------------------");
    Serial.println(payload);

    if (saveMeasurement(payload)) {
        seqNo++;

        if (settingsAvailable) {
            preferences.putLong("nextSeq", seqNo);
        }

        flushQueue();
    }

    unsigned long waitStarted = millis();

    while (millis() - waitStarted < MEASUREMENT_INTERVAL) {
        monitorDoor();
        handleSerialCommands();
        delay(100);
    }
}