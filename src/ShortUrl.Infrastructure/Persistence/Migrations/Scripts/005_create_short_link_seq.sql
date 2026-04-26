-- 005_create_short_link_seq.sql
-- Sequence used by Base62ShortCodeGenerator. Starting offset 1_000_000 keeps
-- generated codes at >= 5 chars from day one (avoids ambiguous 1-2 char codes).

CREATE SEQUENCE IF NOT EXISTS short_link_seq
    START WITH 1000000
    INCREMENT BY 1
    NO CYCLE;
