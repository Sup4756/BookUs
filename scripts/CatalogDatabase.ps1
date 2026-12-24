# Shared SQL helpers for the local catalog preparation workflow. Never logs credentials.
Add-Type -AssemblyName System.Data
function Open-CatalogDatabase([string]$Database) {
    if($Database -notmatch '^BookUs_(Demo|CatalogUAT_[0-9_]+|VnpaySandbox_[0-9_]+)$'){throw 'Database name is outside catalog inspection/clone scope.'}
    $connection=New-Object System.Data.SqlClient.SqlConnection("Server=(localdb)\MSSQLLocalDB;Database=$Database;Trusted_Connection=True;TrustServerCertificate=True;Application Name=BookUsCatalogPreparation")
    $connection.Open();return $connection
}
function Invoke-CatalogTable($Connection,[string]$Sql,$Transaction=$null,$Parameters=@{}) {
    $command=$Connection.CreateCommand();$command.CommandText=$Sql;$command.CommandTimeout=180
    if($Transaction){$command.Transaction=$Transaction}
    foreach($key in $Parameters.Keys){$value=$Parameters[$key];if($null -eq $value){$value=[DBNull]::Value};[void]$command.Parameters.AddWithValue('@'+$key,$value)}
    $adapter=New-Object System.Data.SqlClient.SqlDataAdapter($command);$table=New-Object System.Data.DataTable
    [void]$adapter.Fill($table);return ,$table
}
function Invoke-CatalogNonQuery($Connection,[string]$Sql,$Transaction=$null,$Parameters=@{}) {
    $command=$Connection.CreateCommand();$command.CommandText=$Sql;$command.CommandTimeout=180
    if($Transaction){$command.Transaction=$Transaction}
    foreach($key in $Parameters.Keys){$value=$Parameters[$key];if($null -eq $value){$value=[DBNull]::Value};[void]$command.Parameters.AddWithValue('@'+$key,$value)}
    return $command.ExecuteNonQuery()
}
function Convert-CatalogRows($Table) {
    return @(foreach($row in $Table.Rows){$item=[ordered]@{};foreach($column in $Table.Columns){$item[$column.ColumnName]=if($row[$column] -is [DBNull]){$null}else{$row[$column]}};[pscustomobject]$item})
}
function Get-CatalogHash([string]$Text) {
    $sha=[Security.Cryptography.SHA256]::Create()
    try{return [BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($Text))).Replace('-','')}finally{$sha.Dispose()}
}
function Get-CatalogFingerprint($Connection,$Transaction=$null) {
    $data=@()
    foreach($entry in (Invoke-CatalogTable $Connection 'SELECT s.name AS S,t.name AS T,t.object_id AS O FROM sys.tables t JOIN sys.schemas s ON s.schema_id=t.schema_id WHERE t.is_ms_shipped=0 ORDER BY s.name,t.name' $Transaction).Rows){
        $columns=(Invoke-CatalogTable $Connection "SELECT name FROM sys.columns WHERE object_id=$($entry.O) ORDER BY column_id" $Transaction).Rows
        $keys=(Invoke-CatalogTable $Connection "SELECT c.name FROM sys.indexes i JOIN sys.index_columns ic ON i.object_id=ic.object_id AND i.index_id=ic.index_id JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id WHERE i.is_primary_key=1 AND i.object_id=$($entry.O) ORDER BY ic.key_ordinal" $Transaction).Rows
        $select=(@($columns)|ForEach-Object {'['+$_.name.Replace(']',']]')+']'}) -join ','
        $order=(@($keys)|ForEach-Object {'['+$_.name.Replace(']',']]')+']'}) -join ','
        $table='['+$entry.S.Replace(']',']]')+'].['+$entry.T.Replace(']',']]')+']'
        $sql="SELECT (SELECT $select FROM $table"+$(if($order){" ORDER BY $order"})+' FOR JSON PATH,INCLUDE_NULL_VALUES) AS Value'
        $json=[string](Invoke-CatalogTable $Connection $sql $Transaction).Rows[0].Value
        $data+=[pscustomobject]@{Schema=$entry.S;Name=$entry.T;DataHash=(Get-CatalogHash $json);Rows=[long](Invoke-CatalogTable $Connection "SELECT COUNT_BIG(*) AS C FROM $table" $Transaction).Rows[0].C}
    }
    $schema=[ordered]@{
        Columns=(Convert-CatalogRows (Invoke-CatalogTable $Connection 'SELECT TABLE_NAME,COLUMN_NAME,DATA_TYPE,CHARACTER_MAXIMUM_LENGTH,NUMERIC_PRECISION,NUMERIC_SCALE,IS_NULLABLE FROM INFORMATION_SCHEMA.COLUMNS ORDER BY TABLE_NAME,ORDINAL_POSITION' $Transaction))
        Indexes=(Convert-CatalogRows (Invoke-CatalogTable $Connection 'SELECT OBJECT_NAME(i.object_id) AS T,i.name,i.is_unique,i.filter_definition,c.name AS C,ic.key_ordinal FROM sys.indexes i JOIN sys.index_columns ic ON i.object_id=ic.object_id AND i.index_id=ic.index_id JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id WHERE i.object_id IN (SELECT object_id FROM sys.tables WHERE is_ms_shipped=0) ORDER BY T,i.name,ic.index_column_id' $Transaction))
        ForeignKeys=(Convert-CatalogRows (Invoke-CatalogTable $Connection 'SELECT name,OBJECT_NAME(parent_object_id) AS P,OBJECT_NAME(referenced_object_id) AS R,delete_referential_action_desc,is_disabled,is_not_trusted FROM sys.foreign_keys ORDER BY name' $Transaction))
        Checks=(Convert-CatalogRows (Invoke-CatalogTable $Connection 'SELECT name,OBJECT_NAME(parent_object_id) AS T,definition,is_disabled,is_not_trusted FROM sys.check_constraints ORDER BY name' $Transaction))
    }
    return [pscustomobject]@{Data=$data;Schema=$schema}
}
