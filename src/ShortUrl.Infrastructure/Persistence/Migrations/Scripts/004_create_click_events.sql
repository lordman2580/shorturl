-- 004_create_click_events.sql
-- Append-only click log; periodically batch-flushed by ClickEventFlushService.

CREATE TABLE IF NOT EXISTS click_events (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    short_link_id UUID NOT NULL REFERENCES short_links(id) ON DELETE CASCADE,
    occurred_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    ip TEXT NULL,
    user_agent TEXT NULL,
    referer TEXT NULL
);

CREATE INDEX IF NOT EXISTS ix_click_events_link_time
    ON click_events(short_link_id, occurred_at DESC);
