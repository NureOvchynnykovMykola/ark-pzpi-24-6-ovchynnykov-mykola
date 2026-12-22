--
-- PostgreSQL database dump
--

\restrict mx96mIKszNKCWM6JTCfGsu9s9JBsglWbAjOq27l0L5kg76kXs5I2UzFR40AWlJG

-- Dumped from database version 19.0 (Debian 19.0-2.pgdg13+1)
-- Dumped by pg_dump version 19.0 (Debian 19.0-2.pgdg13+1)

SET statement_timeout = 0;
SET lock_timeout = 0;
SET idle_in_transaction_session_timeout = 0;
SET transaction_timeout = 0;
SET client_encoding = 'UTF8';
SET standard_conforming_strings = on;
SELECT pg_catalog.set_config('search_path', '', false);
SET check_function_bodies = false;
SET xmloption = content;
SET client_min_messages = warning;
SET row_security = off;

SET default_tablespace = '';

SET default_table_access_method = heap;

--
-- Name: acceptances; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.acceptances (
    acceptance_id integer NOT NULL,
    batch_id integer NOT NULL,
    container_id integer NOT NULL,
    user_id integer NOT NULL,
    accepted_at timestamp with time zone DEFAULT now() NOT NULL,
    seal_intact boolean NOT NULL,
    seal_photo_path character varying(300),
    inspection_confirmed boolean NOT NULL,
    notes text
);


--
-- Name: acceptances_acceptance_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.acceptances_acceptance_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: acceptances_acceptance_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.acceptances_acceptance_id_seq OWNED BY public.acceptances.acceptance_id;


--
-- Name: audit_log; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.audit_log (
    audit_log_id bigint NOT NULL,
    user_id integer,
    action character varying(50) NOT NULL,
    entity character varying(50) NOT NULL,
    entity_id character varying(50),
    details jsonb,
    created_at timestamp with time zone DEFAULT now() NOT NULL
);


--
-- Name: audit_log_audit_log_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.audit_log_audit_log_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: audit_log_audit_log_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.audit_log_audit_log_id_seq OWNED BY public.audit_log.audit_log_id;


--
-- Name: batch_container_assignments; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.batch_container_assignments (
    container_assignment_id integer NOT NULL,
    batch_id integer NOT NULL,
    container_id integer NOT NULL,
    assigned_at timestamp with time zone DEFAULT now() NOT NULL,
    removed_at timestamp with time zone,
    CONSTRAINT batch_container_assignments_check CHECK (((removed_at IS NULL) OR (removed_at > assigned_at)))
);


--
-- Name: batch_container_assignments_container_assignment_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.batch_container_assignments_container_assignment_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: batch_container_assignments_container_assignment_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.batch_container_assignments_container_assignment_id_seq OWNED BY public.batch_container_assignments.container_assignment_id;


--
-- Name: calibrations; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.calibrations (
    calibration_id integer NOT NULL,
    probe_id integer NOT NULL,
    calibrated_at timestamp with time zone NOT NULL,
    offset_c numeric(5,2) NOT NULL,
    reference_device character varying(100),
    certificate_number character varying(64),
    performed_by character varying(150),
    next_due_at date
);


--
-- Name: calibrations_calibration_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.calibrations_calibration_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: calibrations_calibration_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.calibrations_calibration_id_seq OWNED BY public.calibrations.calibration_id;


--
-- Name: containers; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.containers (
    container_id integer NOT NULL,
    facility_id integer NOT NULL,
    name character varying(100) NOT NULL,
    qr_code character varying(64) NOT NULL,
    type character varying(20) NOT NULL,
    description character varying(500),
    created_at timestamp with time zone DEFAULT now() NOT NULL,
    CONSTRAINT containers_type_check CHECK (((type)::text = ANY (ARRAY[('Refrigerator'::character varying)::text, ('Freezer'::character varying)::text, ('TransportBox'::character varying)::text])))
);


--
-- Name: containers_container_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.containers_container_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: containers_container_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.containers_container_id_seq OWNED BY public.containers.container_id;


--
-- Name: devices; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.devices (
    device_id integer NOT NULL,
    container_id integer,
    serial_number character varying(64) NOT NULL,
    firmware_version character varying(32),
    certificate_thumbprint character varying(128),
    is_active boolean DEFAULT true NOT NULL,
    last_seen_at timestamp with time zone,
    created_at timestamp with time zone DEFAULT now() NOT NULL
);


--
-- Name: devices_device_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.devices_device_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: devices_device_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.devices_device_id_seq OWNED BY public.devices.device_id;


--
-- Name: door_events; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.door_events (
    door_event_id bigint NOT NULL,
    device_id integer NOT NULL,
    seq_no bigint NOT NULL,
    opened_at timestamp with time zone NOT NULL,
    closed_at timestamp with time zone
);


--
-- Name: door_events_door_event_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.door_events_door_event_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: door_events_door_event_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.door_events_door_event_id_seq OWNED BY public.door_events.door_event_id;


--
-- Name: facilities; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.facilities (
    facility_id integer NOT NULL,
    name character varying(200) NOT NULL,
    address character varying(300),
    time_zone character varying(64) DEFAULT 'Europe/Kyiv'::character varying NOT NULL,
    created_at timestamp with time zone DEFAULT now() NOT NULL
);


--
-- Name: facilities_facility_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.facilities_facility_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: facilities_facility_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.facilities_facility_id_seq OWNED BY public.facilities.facility_id;


--
-- Name: incident_reports; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.incident_reports (
    incident_report_id integer NOT NULL,
    incident_id integer NOT NULL,
    llm_draft text,
    final_text text,
    user_id integer,
    approved_at timestamp with time zone,
    created_at timestamp with time zone DEFAULT now() NOT NULL
);


--
-- Name: incident_reports_incident_report_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.incident_reports_incident_report_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: incident_reports_incident_report_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.incident_reports_incident_report_id_seq OWNED BY public.incident_reports.incident_report_id;


--
-- Name: incidents; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.incidents (
    incident_id integer NOT NULL,
    batch_id integer,
    container_id integer NOT NULL,
    type character varying(20) NOT NULL,
    status character varying(20) DEFAULT 'Open'::character varying NOT NULL,
    started_at timestamp with time zone NOT NULL,
    ended_at timestamp with time zone,
    min_temp_c numeric(5,2),
    max_temp_c numeric(5,2),
    duration_minutes integer,
    user_id integer,
    resolution_note text,
    created_at timestamp with time zone DEFAULT now() NOT NULL,
    CONSTRAINT incidents_status_check CHECK (((status)::text = ANY (ARRAY[('Open'::character varying)::text, ('UnderReview'::character varying)::text, ('Closed'::character varying)::text]))),
    CONSTRAINT incidents_type_check CHECK (((type)::text = ANY (ARRAY[('Excursion'::character varying)::text, ('ProbeFault'::character varying)::text, ('ConnectionLoss'::character varying)::text])))
);


--
-- Name: incidents_incident_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.incidents_incident_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: incidents_incident_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.incidents_incident_id_seq OWNED BY public.incidents.incident_id;


--
-- Name: measurements; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.measurements (
    measurement_id bigint NOT NULL,
    device_id integer NOT NULL,
    seq_no bigint NOT NULL,
    recorded_at timestamp with time zone NOT NULL,
    received_at timestamp with time zone DEFAULT now() NOT NULL,
    probe1_c numeric(5,2),
    probe2_c numeric(5,2),
    door_open boolean NOT NULL
);


--
-- Name: measurements_measurement_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.measurements_measurement_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: measurements_measurement_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.measurements_measurement_id_seq OWNED BY public.measurements.measurement_id;


--
-- Name: probes; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.probes (
    probe_id integer NOT NULL,
    device_id integer NOT NULL,
    channel smallint NOT NULL,
    model character varying(50),
    CONSTRAINT probes_channel_check CHECK ((channel = ANY (ARRAY[1, 2])))
);


--
-- Name: probes_probe_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.probes_probe_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: probes_probe_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.probes_probe_id_seq OWNED BY public.probes.probe_id;


--
-- Name: users; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.users (
    user_id integer NOT NULL,
    facility_id integer,
    email character varying(254) NOT NULL,
    password_hash character varying(200) NOT NULL,
    full_name character varying(150) NOT NULL,
    role character varying(20) NOT NULL,
    locale character varying(10) DEFAULT 'uk-UA'::character varying NOT NULL,
    time_zone character varying(64) DEFAULT 'Europe/Kyiv'::character varying NOT NULL,
    temperature_unit character(1) DEFAULT 'C'::bpchar NOT NULL,
    is_blocked boolean DEFAULT false NOT NULL,
    created_at timestamp with time zone DEFAULT now() NOT NULL,
    CONSTRAINT users_role_check CHECK (((role)::text = ANY (ARRAY[('Admin'::character varying)::text, ('Operator'::character varying)::text, ('MedicalWorker'::character varying)::text]))),
    CONSTRAINT users_temperature_unit_check CHECK ((temperature_unit = ANY (ARRAY['C'::bpchar, 'F'::bpchar])))
);


--
-- Name: users_user_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.users_user_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: users_user_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.users_user_id_seq OWNED BY public.users.user_id;


--
-- Name: vaccine_batches; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.vaccine_batches (
    batch_id integer NOT NULL,
    batch_code character varying(64) NOT NULL,
    vaccine_name character varying(150) NOT NULL,
    manufacturer character varying(150),
    lot_number character varying(64) NOT NULL,
    expiry_date date NOT NULL,
    doses_count integer,
    is_training boolean DEFAULT false NOT NULL,
    min_temp_c numeric(5,2) DEFAULT 2 NOT NULL,
    max_temp_c numeric(5,2) DEFAULT 8 NOT NULL,
    max_excursion_minutes integer DEFAULT 30 NOT NULL,
    storage_instructions text,
    status character varying(20) DEFAULT 'Active'::character varying NOT NULL,
    created_at timestamp with time zone DEFAULT now() NOT NULL,
    CONSTRAINT vaccine_batches_check CHECK ((min_temp_c < max_temp_c)),
    CONSTRAINT vaccine_batches_doses_count_check CHECK ((doses_count >= 0)),
    CONSTRAINT vaccine_batches_max_excursion_minutes_check CHECK ((max_excursion_minutes >= 0)),
    CONSTRAINT vaccine_batches_status_check CHECK (((status)::text = ANY (ARRAY[('Active'::character varying)::text, ('Quarantined'::character varying)::text, ('Released'::character varying)::text, ('WrittenOff'::character varying)::text])))
);


--
-- Name: vaccine_batches_batch_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.vaccine_batches_batch_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: vaccine_batches_batch_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.vaccine_batches_batch_id_seq OWNED BY public.vaccine_batches.batch_id;


--
-- Name: acceptances acceptance_id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.acceptances ALTER COLUMN acceptance_id SET DEFAULT nextval('public.acceptances_acceptance_id_seq'::regclass);


--
-- Name: audit_log audit_log_id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.audit_log ALTER COLUMN audit_log_id SET DEFAULT nextval('public.audit_log_audit_log_id_seq'::regclass);


--
-- Name: batch_container_assignments container_assignment_id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.batch_container_assignments ALTER COLUMN container_assignment_id SET DEFAULT nextval('public.batch_container_assignments_container_assignment_id_seq'::regclass);


--
-- Name: calibrations calibration_id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.calibrations ALTER COLUMN calibration_id SET DEFAULT nextval('public.calibrations_calibration_id_seq'::regclass);


--
-- Name: containers container_id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.containers ALTER COLUMN container_id SET DEFAULT nextval('public.containers_container_id_seq'::regclass);


--
-- Name: devices device_id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.devices ALTER COLUMN device_id SET DEFAULT nextval('public.devices_device_id_seq'::regclass);


--
-- Name: door_events door_event_id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.door_events ALTER COLUMN door_event_id SET DEFAULT nextval('public.door_events_door_event_id_seq'::regclass);


--
-- Name: facilities facility_id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.facilities ALTER COLUMN facility_id SET DEFAULT nextval('public.facilities_facility_id_seq'::regclass);


--
-- Name: incident_reports incident_report_id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.incident_reports ALTER COLUMN incident_report_id SET DEFAULT nextval('public.incident_reports_incident_report_id_seq'::regclass);


--
-- Name: incidents incident_id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.incidents ALTER COLUMN incident_id SET DEFAULT nextval('public.incidents_incident_id_seq'::regclass);


--
-- Name: measurements measurement_id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.measurements ALTER COLUMN measurement_id SET DEFAULT nextval('public.measurements_measurement_id_seq'::regclass);


--
-- Name: probes probe_id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.probes ALTER COLUMN probe_id SET DEFAULT nextval('public.probes_probe_id_seq'::regclass);


--
-- Name: users user_id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.users ALTER COLUMN user_id SET DEFAULT nextval('public.users_user_id_seq'::regclass);


--
-- Name: vaccine_batches batch_id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.vaccine_batches ALTER COLUMN batch_id SET DEFAULT nextval('public.vaccine_batches_batch_id_seq'::regclass);


--
-- Name: acceptances acceptances_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.acceptances
    ADD CONSTRAINT acceptances_pkey PRIMARY KEY (acceptance_id);


--
-- Name: audit_log audit_log_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.audit_log
    ADD CONSTRAINT audit_log_pkey PRIMARY KEY (audit_log_id);


--
-- Name: batch_container_assignments batch_container_assignments_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.batch_container_assignments
    ADD CONSTRAINT batch_container_assignments_pkey PRIMARY KEY (container_assignment_id);


--
-- Name: calibrations calibrations_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.calibrations
    ADD CONSTRAINT calibrations_pkey PRIMARY KEY (calibration_id);


--
-- Name: containers containers_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.containers
    ADD CONSTRAINT containers_pkey PRIMARY KEY (container_id);


--
-- Name: containers containers_qr_code_key; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.containers
    ADD CONSTRAINT containers_qr_code_key UNIQUE (qr_code);


--
-- Name: devices devices_container_id_key; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.devices
    ADD CONSTRAINT devices_container_id_key UNIQUE (container_id);


--
-- Name: devices devices_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.devices
    ADD CONSTRAINT devices_pkey PRIMARY KEY (device_id);


--
-- Name: devices devices_serial_number_key; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.devices
    ADD CONSTRAINT devices_serial_number_key UNIQUE (serial_number);


--
-- Name: door_events door_events_device_id_seq_no_key; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.door_events
    ADD CONSTRAINT door_events_device_id_seq_no_key UNIQUE (device_id, seq_no);


--
-- Name: door_events door_events_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.door_events
    ADD CONSTRAINT door_events_pkey PRIMARY KEY (door_event_id);


--
-- Name: facilities facilities_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.facilities
    ADD CONSTRAINT facilities_pkey PRIMARY KEY (facility_id);


--
-- Name: incident_reports incident_reports_incident_id_key; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.incident_reports
    ADD CONSTRAINT incident_reports_incident_id_key UNIQUE (incident_id);


--
-- Name: incident_reports incident_reports_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.incident_reports
    ADD CONSTRAINT incident_reports_pkey PRIMARY KEY (incident_report_id);


--
-- Name: incidents incidents_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.incidents
    ADD CONSTRAINT incidents_pkey PRIMARY KEY (incident_id);


--
-- Name: measurements measurements_device_id_seq_no_key; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.measurements
    ADD CONSTRAINT measurements_device_id_seq_no_key UNIQUE (device_id, seq_no);


--
-- Name: measurements measurements_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.measurements
    ADD CONSTRAINT measurements_pkey PRIMARY KEY (measurement_id);


--
-- Name: probes probes_device_id_channel_key; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.probes
    ADD CONSTRAINT probes_device_id_channel_key UNIQUE (device_id, channel);


--
-- Name: probes probes_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.probes
    ADD CONSTRAINT probes_pkey PRIMARY KEY (probe_id);


--
-- Name: users users_email_key; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.users
    ADD CONSTRAINT users_email_key UNIQUE (email);


--
-- Name: users users_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.users
    ADD CONSTRAINT users_pkey PRIMARY KEY (user_id);


--
-- Name: vaccine_batches vaccine_batches_batch_code_key; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.vaccine_batches
    ADD CONSTRAINT vaccine_batches_batch_code_key UNIQUE (batch_code);


--
-- Name: vaccine_batches vaccine_batches_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.vaccine_batches
    ADD CONSTRAINT vaccine_batches_pkey PRIMARY KEY (batch_id);


--
-- Name: ix_measurements_device_time; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX ix_measurements_device_time ON public.measurements USING btree (device_id, recorded_at);


--
-- Name: acceptances acceptances_batch_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.acceptances
    ADD CONSTRAINT acceptances_batch_id_fkey FOREIGN KEY (batch_id) REFERENCES public.vaccine_batches(batch_id) ON DELETE RESTRICT;


--
-- Name: acceptances acceptances_container_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.acceptances
    ADD CONSTRAINT acceptances_container_id_fkey FOREIGN KEY (container_id) REFERENCES public.containers(container_id) ON DELETE RESTRICT;


--
-- Name: acceptances acceptances_user_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.acceptances
    ADD CONSTRAINT acceptances_user_id_fkey FOREIGN KEY (user_id) REFERENCES public.users(user_id) ON DELETE RESTRICT;


--
-- Name: audit_log audit_log_user_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.audit_log
    ADD CONSTRAINT audit_log_user_id_fkey FOREIGN KEY (user_id) REFERENCES public.users(user_id) ON DELETE SET NULL;


--
-- Name: batch_container_assignments batch_container_assignments_batch_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.batch_container_assignments
    ADD CONSTRAINT batch_container_assignments_batch_id_fkey FOREIGN KEY (batch_id) REFERENCES public.vaccine_batches(batch_id) ON DELETE CASCADE;


--
-- Name: batch_container_assignments batch_container_assignments_container_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.batch_container_assignments
    ADD CONSTRAINT batch_container_assignments_container_id_fkey FOREIGN KEY (container_id) REFERENCES public.containers(container_id) ON DELETE RESTRICT;


--
-- Name: calibrations calibrations_probe_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.calibrations
    ADD CONSTRAINT calibrations_probe_id_fkey FOREIGN KEY (probe_id) REFERENCES public.probes(probe_id) ON DELETE CASCADE;


--
-- Name: containers containers_facility_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.containers
    ADD CONSTRAINT containers_facility_id_fkey FOREIGN KEY (facility_id) REFERENCES public.facilities(facility_id) ON DELETE RESTRICT;


--
-- Name: devices devices_container_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.devices
    ADD CONSTRAINT devices_container_id_fkey FOREIGN KEY (container_id) REFERENCES public.containers(container_id) ON DELETE SET NULL;


--
-- Name: door_events door_events_device_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.door_events
    ADD CONSTRAINT door_events_device_id_fkey FOREIGN KEY (device_id) REFERENCES public.devices(device_id) ON DELETE RESTRICT;


--
-- Name: incident_reports incident_reports_incident_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.incident_reports
    ADD CONSTRAINT incident_reports_incident_id_fkey FOREIGN KEY (incident_id) REFERENCES public.incidents(incident_id) ON DELETE CASCADE;


--
-- Name: incident_reports incident_reports_user_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.incident_reports
    ADD CONSTRAINT incident_reports_user_id_fkey FOREIGN KEY (user_id) REFERENCES public.users(user_id) ON DELETE SET NULL;


--
-- Name: incidents incidents_batch_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.incidents
    ADD CONSTRAINT incidents_batch_id_fkey FOREIGN KEY (batch_id) REFERENCES public.vaccine_batches(batch_id) ON DELETE RESTRICT;


--
-- Name: incidents incidents_container_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.incidents
    ADD CONSTRAINT incidents_container_id_fkey FOREIGN KEY (container_id) REFERENCES public.containers(container_id) ON DELETE RESTRICT;


--
-- Name: incidents incidents_user_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.incidents
    ADD CONSTRAINT incidents_user_id_fkey FOREIGN KEY (user_id) REFERENCES public.users(user_id) ON DELETE SET NULL;


--
-- Name: measurements measurements_device_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.measurements
    ADD CONSTRAINT measurements_device_id_fkey FOREIGN KEY (device_id) REFERENCES public.devices(device_id) ON DELETE RESTRICT;


--
-- Name: probes probes_device_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.probes
    ADD CONSTRAINT probes_device_id_fkey FOREIGN KEY (device_id) REFERENCES public.devices(device_id) ON DELETE CASCADE;


--
-- Name: users users_facility_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.users
    ADD CONSTRAINT users_facility_id_fkey FOREIGN KEY (facility_id) REFERENCES public.facilities(facility_id) ON DELETE SET NULL;


--
-- PostgreSQL database dump complete
--

\unrestrict mx96mIKszNKCWM6JTCfGsu9s9JBsglWbAjOq27l0L5kg76kXs5I2UzFR40AWlJG

