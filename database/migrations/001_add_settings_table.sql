-- =====================================================================
-- MIGRATION 001 - add the `settings` table
--
-- Added in the Settings revision (commit 02de60d). Key/value store
-- behind the Settings screen: business profile printed on reports,
-- Critical/High stock thresholds, last backup time.
--
-- The app also runs this itself on start-up (Data\Database.vb ->
-- EnsureSchema), so you only need it to upgrade an older database by
-- hand. Safe to run more than once.
--
--   C:\xampp\mysql\bin\mysql.exe -u root < database\migrations\001_add_settings_table.sql
-- =====================================================================

USE `sublimationinventory`;

CREATE TABLE IF NOT EXISTS `settings` (
  `SettingKey`   VARCHAR(64)  NOT NULL,
  `SettingValue` VARCHAR(500) DEFAULT NULL,
  PRIMARY KEY (`SettingKey`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
