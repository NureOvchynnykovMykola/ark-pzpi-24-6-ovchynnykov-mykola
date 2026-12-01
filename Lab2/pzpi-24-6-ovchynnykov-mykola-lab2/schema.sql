--
-- PostgreSQL database dump
--

\restrict KHm0UcWlfZ8FzqdElVcME9nnxAxBpPwcvbnkMZ0Q4MpH5WUSFccBF0x9EDIkCav

-- Dumped from database version 19.0
-- Dumped by pg_dump version 19.0

-- Started on 2026-12-01 16:41:10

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
-- TOC entry 225 (class 1259 OID 16391)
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
-- TOC entry 226 (class 1259 OID 16404)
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
-- TOC entry 5265 (class 0 OID 0)
-- Dependencies: 226
-- Name: acceptances_acceptance_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.acceptances_acceptance_id_seq OWNED BY public.acceptances.acceptance_id;


--
-- TOC entry 227 (class 1259 OID 16405)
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
-- TOC entry 228 (class 1259 OID 16415)
-- Name: audit_log_audit_log_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.audit_log_audit_log_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- TOC entry 5266 (class 0 OID 0)
-- Dependencies: 228
-- Name: audit_log_audit_log_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.audit_log_audit_log_id_seq OWNED BY public.audit_log.audit_log_id;


--
-- TOC entry 229 (class 1259 OID 16416)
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
-- TOC entry 230 (class 1259 OID 16425)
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
-- TOC entry 5267 (class 0 OID 0)
-- Dependencies: 230
-- Name: batch_container_assignments_container_assignment_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.batch_container_assignments_container_assignment_id_seq OWNED BY public.batch_container_assignments.container_assignment_id;


--
-- TOC entry 231 (class 1259 OID 16426)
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
-- TOC entry 232 (class 1259 OID 16433)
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
-- TOC entry 5268 (class 0 OID 0)
-- Dependencies: 232
-- Name: calibrations_calibration_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.calibrations_calibration_id_seq OWNED BY public.calibrations.calibration_id;


--
-- TOC entry 233 (class 1259 OID 16434)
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
-- TOC entry 234 (class 1259 OID 16447)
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
-- TOC entry 5269 (class 0 OID 0)
-- Dependencies: 234
-- Name: containers_container_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.containers_container_id_seq OWNED BY public.containers.container_id;


--
-- TOC entry 235 (class 1259 OID 16448)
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
-- TOC entry 236 (class 1259 OID 16457)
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
-- TOC entry 5270 (class 0 OID 0)
-- Dependencies: 236
-- Name: devices_device_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.devices_device_id_seq OWNED BY public.devices.device_id;


--
-- TOC entry 237 (class 1259 OID 16458)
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
-- TOC entry 238 (class 1259 OID 16465)
-- Name: door_events_door_event_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.door_events_door_event_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- TOC entry 5271 (class 0 OID 0)
-- Dependencies: 238
-- Name: door_events_door_event_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.door_events_door_event_id_seq OWNED BY public.door_events.door_event_id;


--
-- TOC entry 239 (class 1259 OID 16466)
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
-- TOC entry 240 (class 1259 OID 16477)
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
-- TOC entry 5272 (class 0 OID 0)
-- Dependencies: 240
-- Name: facilities_facility_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.facilities_facility_id_seq OWNED BY public.facilities.facility_id;


--
-- TOC entry 241 (class 1259 OID 16478)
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
-- TOC entry 242 (class 1259 OID 16487)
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
-- TOC entry 5273 (class 0 OID 0)
-- Dependencies: 242
-- Name: incident_reports_incident_report_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.incident_reports_incident_report_id_seq OWNED BY public.incident_reports.incident_report_id;


--
-- TOC entry 243 (class 1259 OID 16488)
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
-- TOC entry 244 (class 1259 OID 16503)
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
-- TOC entry 5274 (class 0 OID 0)
-- Dependencies: 244
-- Name: incidents_incident_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.incidents_incident_id_seq OWNED BY public.incidents.incident_id;


--
-- TOC entry 245 (class 1259 OID 16504)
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
-- TOC entry 246 (class 1259 OID 16514)
-- Name: measurements_measurement_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.measurements_measurement_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- TOC entry 5275 (class 0 OID 0)
-- Dependencies: 246
-- Name: measurements_measurement_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.measurements_measurement_id_seq OWNED BY public.measurements.measurement_id;


--
-- TOC entry 247 (class 1259 OID 16515)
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
-- TOC entry 248 (class 1259 OID 16522)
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
-- TOC entry 5276 (class 0 OID 0)
-- Dependencies: 248
-- Name: probes_probe_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.probes_probe_id_seq OWNED BY public.probes.probe_id;


--
-- TOC entry 249 (class 1259 OID 16523)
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
-- TOC entry 250 (class 1259 OID 16545)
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
-- TOC entry 5277 (class 0 OID 0)
-- Dependencies: 250
-- Name: users_user_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.users_user_id_seq OWNED BY public.users.user_id;


--
-- TOC entry 251 (class 1259 OID 16546)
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
-- TOC entry 252 (class 1259 OID 16572)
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
-- TOC entry 5278 (class 0 OID 0)
-- Dependencies: 252
-- Name: vaccine_batches_batch_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.vaccine_batches_batch_id_seq OWNED BY public.vaccine_batches.batch_id;


--
-- TOC entry 4966 (class 2604 OID 16573)
-- Name: acceptances acceptance_id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.acceptances ALTER COLUMN acceptance_id SET DEFAULT nextval('public.acceptances_acceptance_id_seq'::regclass);


--
-- TOC entry 4968 (class 2604 OID 16574)
-- Name: audit_log audit_log_id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.audit_log ALTER COLUMN audit_log_id SET DEFAULT nextval('public.audit_log_audit_log_id_seq'::regclass);


--
-- TOC entry 4970 (class 2604 OID 16575)
-- Name: batch_container_assignments container_assignment_id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.batch_container_assignments ALTER COLUMN container_assignment_id SET DEFAULT nextval('public.batch_container_assignments_container_assignment_id_seq'::regclass);


--
-- TOC entry 4972 (class 2604 OID 16576)
-- Name: calibrations calibration_id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.calibrations ALTER COLUMN calibration_id SET DEFAULT nextval('public.calibrations_calibration_id_seq'::regclass);


--
-- TOC entry 4973 (class 2604 OID 16577)
-- Name: containers container_id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.containers ALTER COLUMN container_id SET DEFAULT nextval('public.containers_container_id_seq'::regclass);


--
-- TOC entry 4975 (class 2604 OID 16578)
-- Name: devices device_id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.devices ALTER COLUMN device_id SET DEFAULT nextval('public.devices_device_id_seq'::regclass);


--
-- TOC entry 4978 (class 2604 OID 16579)
-- Name: door_events door_event_id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.door_events ALTER COLUMN door_event_id SET DEFAULT nextval('public.door_events_door_event_id_seq'::regclass);


--
-- TOC entry 4979 (class 2604 OID 16580)
-- Name: facilities facility_id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.facilities ALTER COLUMN facility_id SET DEFAULT nextval('public.facilities_facility_id_seq'::regclass);


--
-- TOC entry 4982 (class 2604 OID 16581)
-- Name: incident_reports incident_report_id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.incident_reports ALTER COLUMN incident_report_id SET DEFAULT nextval('public.incident_reports_incident_report_id_seq'::regclass);


--
-- TOC entry 4984 (class 2604 OID 16582)
-- Name: incidents incident_id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.incidents ALTER COLUMN incident_id SET DEFAULT nextval('public.incidents_incident_id_seq'::regclass);


--
-- TOC entry 4987 (class 2604 OID 16583)
-- Name: measurements measurement_id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.measurements ALTER COLUMN measurement_id SET DEFAULT nextval('public.measurements_measurement_id_seq'::regclass);


--
-- TOC entry 4989 (class 2604 OID 16584)
-- Name: probes probe_id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.probes ALTER COLUMN probe_id SET DEFAULT nextval('public.probes_probe_id_seq'::regclass);


--
-- TOC entry 4990 (class 2604 OID 16585)
-- Name: users user_id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.users ALTER COLUMN user_id SET DEFAULT nextval('public.users_user_id_seq'::regclass);


--
-- TOC entry 4996 (class 2604 OID 16586)
-- Name: vaccine_batches batch_id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.vaccine_batches ALTER COLUMN batch_id SET DEFAULT nextval('public.vaccine_batches_batch_id_seq'::regclass);


--
-- TOC entry 5015 (class 2606 OID 16588)
-- Name: acceptances acceptances_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.acceptances
    ADD CONSTRAINT acceptances_pkey PRIMARY KEY (acceptance_id);


--
-- TOC entry 5017 (class 2606 OID 16590)
-- Name: audit_log audit_log_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.audit_log
    ADD CONSTRAINT audit_log_pkey PRIMARY KEY (audit_log_id);


--
-- TOC entry 5019 (class 2606 OID 16592)
-- Name: batch_container_assignments batch_container_assignments_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.batch_container_assignments
    ADD CONSTRAINT batch_container_assignments_pkey PRIMARY KEY (container_assignment_id);


--
-- TOC entry 5021 (class 2606 OID 16594)
-- Name: calibrations calibrations_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.calibrations
    ADD CONSTRAINT calibrations_pkey PRIMARY KEY (calibration_id);


--
-- TOC entry 5023 (class 2606 OID 16596)
-- Name: containers containers_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.containers
    ADD CONSTRAINT containers_pkey PRIMARY KEY (container_id);


--
-- TOC entry 5025 (class 2606 OID 16598)
-- Name: containers containers_qr_code_key; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.containers
    ADD CONSTRAINT containers_qr_code_key UNIQUE (qr_code);


--
-- TOC entry 5027 (class 2606 OID 16600)
-- Name: devices devices_container_id_key; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.devices
    ADD CONSTRAINT devices_container_id_key UNIQUE (container_id);


--
-- TOC entry 5029 (class 2606 OID 16602)
-- Name: devices devices_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.devices
    ADD CONSTRAINT devices_pkey PRIMARY KEY (device_id);


--
-- TOC entry 5031 (class 2606 OID 16604)
-- Name: devices devices_serial_number_key; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.devices
    ADD CONSTRAINT devices_serial_number_key UNIQUE (serial_number);


--
-- TOC entry 5033 (class 2606 OID 16606)
-- Name: door_events door_events_device_id_seq_no_key; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.door_events
    ADD CONSTRAINT door_events_device_id_seq_no_key UNIQUE (device_id, seq_no);


--
-- TOC entry 5035 (class 2606 OID 16608)
-- Name: door_events door_events_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.door_events
    ADD CONSTRAINT door_events_pkey PRIMARY KEY (door_event_id);


--
-- TOC entry 5037 (class 2606 OID 16610)
-- Name: facilities facilities_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.facilities
    ADD CONSTRAINT facilities_pkey PRIMARY KEY (facility_id);


--
-- TOC entry 5039 (class 2606 OID 16612)
-- Name: incident_reports incident_reports_incident_id_key; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.incident_reports
    ADD CONSTRAINT incident_reports_incident_id_key UNIQUE (incident_id);


--
-- TOC entry 5041 (class 2606 OID 16614)
-- Name: incident_reports incident_reports_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.incident_reports
    ADD CONSTRAINT incident_reports_pkey PRIMARY KEY (incident_report_id);


--
-- TOC entry 5043 (class 2606 OID 16616)
-- Name: incidents incidents_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.incidents
    ADD CONSTRAINT incidents_pkey PRIMARY KEY (incident_id);


--
-- TOC entry 5046 (class 2606 OID 16618)
-- Name: measurements measurements_device_id_seq_no_key; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.measurements
    ADD CONSTRAINT measurements_device_id_seq_no_key UNIQUE (device_id, seq_no);


--
-- TOC entry 5048 (class 2606 OID 16620)
-- Name: measurements measurements_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.measurements
    ADD CONSTRAINT measurements_pkey PRIMARY KEY (measurement_id);


--
-- TOC entry 5050 (class 2606 OID 16622)
-- Name: probes probes_device_id_channel_key; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.probes
    ADD CONSTRAINT probes_device_id_channel_key UNIQUE (device_id, channel);


--
-- TOC entry 5052 (class 2606 OID 16624)
-- Name: probes probes_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.probes
    ADD CONSTRAINT probes_pkey PRIMARY KEY (probe_id);


--
-- TOC entry 5054 (class 2606 OID 16626)
-- Name: users users_email_key; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.users
    ADD CONSTRAINT users_email_key UNIQUE (email);


--
-- TOC entry 5056 (class 2606 OID 16628)
-- Name: users users_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.users
    ADD CONSTRAINT users_pkey PRIMARY KEY (user_id);


--
-- TOC entry 5058 (class 2606 OID 16630)
-- Name: vaccine_batches vaccine_batches_batch_code_key; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.vaccine_batches
    ADD CONSTRAINT vaccine_batches_batch_code_key UNIQUE (batch_code);


--
-- TOC entry 5060 (class 2606 OID 16632)
-- Name: vaccine_batches vaccine_batches_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.vaccine_batches
    ADD CONSTRAINT vaccine_batches_pkey PRIMARY KEY (batch_id);


--
-- TOC entry 5044 (class 1259 OID 16633)
-- Name: ix_measurements_device_time; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX ix_measurements_device_time ON public.measurements USING btree (device_id, recorded_at);


--
-- TOC entry 5061 (class 2606 OID 16634)
-- Name: acceptances acceptances_batch_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.acceptances
    ADD CONSTRAINT acceptances_batch_id_fkey FOREIGN KEY (batch_id) REFERENCES public.vaccine_batches(batch_id) ON DELETE RESTRICT;


--
-- TOC entry 5062 (class 2606 OID 16639)
-- Name: acceptances acceptances_container_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.acceptances
    ADD CONSTRAINT acceptances_container_id_fkey FOREIGN KEY (container_id) REFERENCES public.containers(container_id) ON DELETE RESTRICT;


--
-- TOC entry 5063 (class 2606 OID 16644)
-- Name: acceptances acceptances_user_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.acceptances
    ADD CONSTRAINT acceptances_user_id_fkey FOREIGN KEY (user_id) REFERENCES public.users(user_id) ON DELETE RESTRICT;


--
-- TOC entry 5064 (class 2606 OID 16649)
-- Name: audit_log audit_log_user_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.audit_log
    ADD CONSTRAINT audit_log_user_id_fkey FOREIGN KEY (user_id) REFERENCES public.users(user_id) ON DELETE SET NULL;


--
-- TOC entry 5065 (class 2606 OID 16654)
-- Name: batch_container_assignments batch_container_assignments_batch_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.batch_container_assignments
    ADD CONSTRAINT batch_container_assignments_batch_id_fkey FOREIGN KEY (batch_id) REFERENCES public.vaccine_batches(batch_id) ON DELETE CASCADE;


--
-- TOC entry 5066 (class 2606 OID 16659)
-- Name: batch_container_assignments batch_container_assignments_container_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.batch_container_assignments
    ADD CONSTRAINT batch_container_assignments_container_id_fkey FOREIGN KEY (container_id) REFERENCES public.containers(container_id) ON DELETE RESTRICT;


--
-- TOC entry 5067 (class 2606 OID 16664)
-- Name: calibrations calibrations_probe_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.calibrations
    ADD CONSTRAINT calibrations_probe_id_fkey FOREIGN KEY (probe_id) REFERENCES public.probes(probe_id) ON DELETE CASCADE;


--
-- TOC entry 5068 (class 2606 OID 16669)
-- Name: containers containers_facility_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.containers
    ADD CONSTRAINT containers_facility_id_fkey FOREIGN KEY (facility_id) REFERENCES public.facilities(facility_id) ON DELETE RESTRICT;


--
-- TOC entry 5069 (class 2606 OID 16674)
-- Name: devices devices_container_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.devices
    ADD CONSTRAINT devices_container_id_fkey FOREIGN KEY (container_id) REFERENCES public.containers(container_id) ON DELETE SET NULL;


--
-- TOC entry 5070 (class 2606 OID 16679)
-- Name: door_events door_events_device_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.door_events
    ADD CONSTRAINT door_events_device_id_fkey FOREIGN KEY (device_id) REFERENCES public.devices(device_id) ON DELETE RESTRICT;


--
-- TOC entry 5071 (class 2606 OID 16684)
-- Name: incident_reports incident_reports_incident_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.incident_reports
    ADD CONSTRAINT incident_reports_incident_id_fkey FOREIGN KEY (incident_id) REFERENCES public.incidents(incident_id) ON DELETE CASCADE;


--
-- TOC entry 5072 (class 2606 OID 16689)
-- Name: incident_reports incident_reports_user_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.incident_reports
    ADD CONSTRAINT incident_reports_user_id_fkey FOREIGN KEY (user_id) REFERENCES public.users(user_id) ON DELETE SET NULL;


--
-- TOC entry 5073 (class 2606 OID 16694)
-- Name: incidents incidents_batch_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.incidents
    ADD CONSTRAINT incidents_batch_id_fkey FOREIGN KEY (batch_id) REFERENCES public.vaccine_batches(batch_id) ON DELETE RESTRICT;


--
-- TOC entry 5074 (class 2606 OID 16699)
-- Name: incidents incidents_container_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.incidents
    ADD CONSTRAINT incidents_container_id_fkey FOREIGN KEY (container_id) REFERENCES public.containers(container_id) ON DELETE RESTRICT;


--
-- TOC entry 5075 (class 2606 OID 16704)
-- Name: incidents incidents_user_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.incidents
    ADD CONSTRAINT incidents_user_id_fkey FOREIGN KEY (user_id) REFERENCES public.users(user_id) ON DELETE SET NULL;


--
-- TOC entry 5076 (class 2606 OID 16709)
-- Name: measurements measurements_device_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.measurements
    ADD CONSTRAINT measurements_device_id_fkey FOREIGN KEY (device_id) REFERENCES public.devices(device_id) ON DELETE RESTRICT;


--
-- TOC entry 5077 (class 2606 OID 16714)
-- Name: probes probes_device_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.probes
    ADD CONSTRAINT probes_device_id_fkey FOREIGN KEY (device_id) REFERENCES public.devices(device_id) ON DELETE CASCADE;


--
-- TOC entry 5078 (class 2606 OID 16719)
-- Name: users users_facility_id_fkey; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.users
    ADD CONSTRAINT users_facility_id_fkey FOREIGN KEY (facility_id) REFERENCES public.facilities(facility_id) ON DELETE SET NULL;


-- Completed on 2026-12-01 16:41:10

--
-- PostgreSQL database dump complete
--

\unrestrict KHm0UcWlfZ8FzqdElVcME9nnxAxBpPwcvbnkMZ0Q4MpH5WUSFccBF0x9EDIkCav

