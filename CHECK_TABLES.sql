-- Tabloları kontrol et
SELECT TABLE_NAME 
FROM INFORMATION_SCHEMA.TABLES 
WHERE TABLE_NAME IN ('TabloGecis', 'TabloTanimsizAraclar', 'TabloAbone')
ORDER BY TABLE_NAME;

-- Record sayıları
SELECT 
    'TabloGecis' AS TableName,
    COUNT(*) AS RecordCount
FROM TabloGecis
UNION ALL
SELECT 
    'TabloTanimsizAraclar',
    COUNT(*) 
FROM TabloTanimsizAraclar
UNION ALL
SELECT 
    'TabloAbone',
    COUNT(*)
FROM TabloAbone;

-- TabloGecis kolons
SELECT COLUMN_NAME, DATA_TYPE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'TabloGecis'
ORDER BY ORDINAL_POSITION;

-- TabloTanimsizAraclar kolonlar
SELECT COLUMN_NAME, DATA_TYPE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'TabloTanimsizAraclar'
ORDER BY ORDINAL_POSITION;
