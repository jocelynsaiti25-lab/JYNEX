-- =====================================================================
--  ETBOTFARMA WEB - Migración: agregar activo al LOTE (HU-17 eliminar medicamento y lote)
--
--  Úsalo SOLO si tu base ya está en la versión 2 y la tabla lote
--  todavía NO tiene la columna activo (tu computadora, tu Codespace).
--  Si vas a crear la base desde cero, usa database/etbotfarma_mysql_v2.sql (ya la trae).
--
--  Ejecútalo UNA sola vez:
--      mysql -u root -p < database/migracion_activo_lote.sql
--
--  Los lotes que ya existen quedan activos.
-- =====================================================================

USE etbotfarma;

ALTER TABLE lote ADD COLUMN activo BOOLEAN NOT NULL DEFAULT TRUE AFTER stock;

SELECT 'Columna activo agregada a lote' AS resultado;
