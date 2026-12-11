using Oracle.ManagedDataAccess.Client;
using System.Data;
internal static class Db {
 public static async Task<OracleConnection> Open(){var c=new OracleConnection(Environment.GetEnvironmentVariable("ORACLE_CONNECTION_STRING") ?? throw new InvalidOperationException("Oracle no configurado")); try {await c.OpenAsync();return c;}catch{c.Dispose();throw;}}
 public static OracleCommand Cmd(OracleConnection c,string sql,params object[] args){var cmd=c.CreateCommand();cmd.BindByName=true;cmd.CommandText=sql; for(int i=0;i<args.Length;i++){var p=cmd.Parameters.Add("p"+i,args[i] switch {int=>OracleDbType.Int32,decimal=>OracleDbType.Decimal,DateTime=>OracleDbType.TimeStamp,_=>OracleDbType.Varchar2});p.Value=args[i]??DBNull.Value;}return cmd;}
 public static async Task<object?> Scalar(OracleConnection c,string sql,params object[] args){using var cmd=Cmd(c,sql,args);return await cmd.ExecuteScalarAsync();}
 public static async Task<int> Exec(OracleConnection c,string sql,params object[] args){using var cmd=Cmd(c,sql,args);return await cmd.ExecuteNonQueryAsync();}
 public static async Task<int> Insert(OracleConnection c,string sql,params object[] args){using var cmd=Cmd(c,sql+" RETURNING ID INTO :newid",args);var p=cmd.Parameters.Add("newid",OracleDbType.Int32);p.Direction=ParameterDirection.Output;await cmd.ExecuteNonQueryAsync();return int.Parse(p.Value.ToString()!);}
 public static bool Qa=>Environment.GetEnvironmentVariable("QA_DEFECTS")=="true";
}
