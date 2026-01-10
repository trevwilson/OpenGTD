-- Create PowerSync publication for logical replication
-- This allows PowerSync to receive changes from PostgreSQL
CREATE PUBLICATION powersync FOR ALL TABLES;
