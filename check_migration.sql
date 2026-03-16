-- Kontrol: TabloKamera kolonları
SELECT COLUMN_NAME, DATA_TYPE, IS_NULLABLE, CHARACTER_MAXIMUM_LENGTH
FROM INFORMATION_SCHEMA.COLUMNS 
WHERE TABLE_NAME='TabloKamera' 
ORDER BY ORDINAL_POSITION;

-- Kontrol: Index'ler
SELECT name, type_desc
FROM sys.indexes
WHERE object_id = OBJECT_ID('TabloKamera');

-- Kontrol: Veriye LocationCode set et (opsiyonel test)
-- UPDATE TabloKamera SET LocationCode = 'test-machine-id' WHERE ID = 1;
