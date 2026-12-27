-- AFTERFALL — PostgreSQL 16 Schema (Stage 4 Multiplayer Backend)

CREATE TABLE IF NOT EXISTS users (
    user_id        VARCHAR(48) PRIMARY KEY,
    username       VARCHAR(64) NOT NULL UNIQUE,
    password_hash  TEXT NOT NULL,
    created_at_utc TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS game_servers (
    server_id       VARCHAR(48) PRIMARY KEY,
    name            VARCHAR(128) NOT NULL,
    region          VARCHAR(32) NOT NULL,
    mode            SMALLINT NOT NULL,
    max_players     SMALLINT NOT NULL DEFAULT 20 CHECK (max_players > 0 AND max_players <= 20),
    tick_rate_hz    SMALLINT NOT NULL DEFAULT 20,
    is_online       BOOLEAN NOT NULL DEFAULT TRUE,
    updated_at_utc  TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS alliances (
    alliance_id     VARCHAR(48) PRIMARY KEY,
    name            VARCHAR(96) NOT NULL,
    leader_user_id  VARCHAR(48) NOT NULL REFERENCES users(user_id) ON DELETE CASCADE,
    server_id       VARCHAR(48) NOT NULL REFERENCES game_servers(server_id) ON DELETE CASCADE,
    created_at_utc  TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS world_snapshots (
    snapshot_id     BIGSERIAL PRIMARY KEY,
    server_id       VARCHAR(48) NOT NULL REFERENCES game_servers(server_id) ON DELETE CASCADE,
    server_tick     BIGINT NOT NULL,
    payload_json    JSONB NOT NULL,
    created_at_utc  TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_world_snapshots_server_tick ON world_snapshots (server_id, server_tick DESC);

CREATE TABLE IF NOT EXISTS season_rankings (
    season_id       VARCHAR(32) NOT NULL,
    user_id         VARCHAR(48) NOT NULL REFERENCES users(user_id) ON DELETE CASCADE,
    mode            SMALLINT NOT NULL,
    days_survived   INT NOT NULL DEFAULT 0,
    score           INT NOT NULL DEFAULT 0,
    updated_at_utc  TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (season_id, user_id, mode)
);

CREATE INDEX IF NOT EXISTS idx_season_rankings_score ON season_rankings (season_id, mode, score DESC);

CREATE TABLE IF NOT EXISTS solo_cloud_backups (
    user_id          VARCHAR(48) PRIMARY KEY,
    world_seed       INT NOT NULL,
    save_json        JSONB NOT NULL,
    uploaded_at_utc  TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
