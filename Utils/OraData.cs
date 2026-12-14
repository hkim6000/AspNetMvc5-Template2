using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Threading.Tasks;
using Oracle.ManagedDataAccess.Client;

namespace AspNetMvc52.Utils
{
    public class OraData
    {
        public string OraConnString = ConnectionString("OraDb");

        public OraData()
        {
        }

        public OraData(string connectionString)
        {
            OraConnString = connectionString;
        }

        private static string ConnectionString(string name)
        {
            ConnectionStringSettings setting = ConfigurationManager.ConnectionStrings[name];
            return setting == null ? string.Empty : setting.ConnectionString;
        }

        public async Task<(DataTable dt, string emsg)> GetData(string sSql, List<OracleParameter> parameters = null)
        {
            string emsg = string.Empty;
            DataTable dt = new DataTable();

            using (OracleConnection conn = new OracleConnection(OraConnString))
            using (OracleCommand cmd = new OracleCommand())
            {
                try
                {
                    await conn.OpenAsync();
                    cmd.Connection = conn;
                    cmd.BindByName = true;
                    cmd.CommandText = sSql;

                    if (parameters != null)
                    {
                        foreach (OracleParameter p in parameters) cmd.Parameters.Add(p);
                    }

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        dt.Load(reader);
                    }
                }
                catch (Exception ex)
                {
                    emsg = AppAcross.ErrorPrefix + ex.Message;
                }
            }

            return (dt, emsg);
        }

        public async Task<(DataSet ds, string emsg)> GetDataSet(List<string> sSql, List<OracleParameter> parameters = null)
        {
            string emsg = string.Empty;
            DataSet ds = new DataSet();

            using (OracleConnection conn = new OracleConnection(OraConnString))
            using (OracleCommand cmd = new OracleCommand())
            {
                try
                {
                    await conn.OpenAsync();
                    cmd.Connection = conn;
                    cmd.BindByName = true;

                    for (int i = 0; i < sSql.Count; i++)
                    {
                        if (string.IsNullOrWhiteSpace(sSql[i])) continue;

                        cmd.CommandText = sSql[i];
                        cmd.Parameters.Clear();
                        if (parameters != null)
                        {
                            foreach (OracleParameter p in parameters) cmd.Parameters.Add(p);
                        }

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            DataTable dt = new DataTable("Table" + i);
                            dt.Load(reader);
                            ds.Tables.Add(dt);
                        }
                    }
                }
                catch (Exception ex)
                {
                    emsg = AppAcross.ErrorPrefix + ex.Message;
                }
            }

            return (ds, emsg);
        }

        public async Task<string> PutData(List<string> sSql, List<OracleParameter> parameters = null)
        {
            string result = string.Empty;

            using (OracleConnection conn = new OracleConnection(OraConnString))
            {
                try
                {
                    await conn.OpenAsync();
                }
                catch (Exception ex)
                {
                    return AppAcross.ErrorPrefix + ex.Message;
                }

                using (OracleTransaction tran = conn.BeginTransaction())
                using (OracleCommand cmd = new OracleCommand())
                {
                    cmd.Connection = conn;
                    cmd.Transaction = tran;
                    cmd.BindByName = true;

                    try
                    {
                        foreach (string sql in sSql)
                        {
                            if (string.IsNullOrWhiteSpace(sql)) continue;

                            cmd.CommandText = sql;
                            cmd.Parameters.Clear();
                            if (parameters != null)
                            {
                                foreach (OracleParameter p in parameters) cmd.Parameters.Add(p);
                            }

                            await cmd.ExecuteNonQueryAsync();
                        }

                        tran.Commit();
                    }
                    catch (Exception ex)
                    {
                        try { tran.Rollback(); } catch { }
                        result = AppAcross.ErrorPrefix + ex.Message;
                    }
                }
            }

            return result;
        }
    }
}
