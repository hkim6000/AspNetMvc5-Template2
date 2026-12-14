using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Threading.Tasks;

namespace AspNetMvc52.Utils
{
    public class SqlData
    {
        public string SqlConnString = ConnectionString("SqlDb");

        public SqlData()
        {
        }

        public SqlData(string connectionString)
        {
            SqlConnString = connectionString;
        }

        private static string ConnectionString(string name)
        {
            ConnectionStringSettings setting = ConfigurationManager.ConnectionStrings[name];
            return setting == null ? string.Empty : setting.ConnectionString;
        }

        public async Task<(DataTable dt, string emsg)> GetData(string sSql, List<SqlParameter> parameters = null)
        {
            string emsg = string.Empty;
            DataTable dt = new DataTable();

            using (SqlConnection conn = new SqlConnection(SqlConnString))
            using (SqlCommand cmd = new SqlCommand(sSql, conn))
            using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
            {
                try
                {
                    await conn.OpenAsync();
                    if (parameters != null)
                    {
                        foreach (SqlParameter p in parameters) cmd.Parameters.Add(p);
                    }
                    adapter.Fill(dt);
                }
                catch (Exception ex)
                {
                    emsg = AppAcross.ErrorPrefix + ex.Message;
                }
                finally
                {
                    cmd.Parameters.Clear();
                }
            }

            return (dt, emsg);
        }

        public async Task<(DataSet ds, string emsg)> GetDataSet(string sSql, List<SqlParameter> parameters = null)
        {
            string emsg = string.Empty;
            DataSet ds = new DataSet();

            using (SqlConnection conn = new SqlConnection(SqlConnString))
            using (SqlCommand cmd = new SqlCommand(sSql, conn))
            using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
            {
                try
                {
                    await conn.OpenAsync();
                    if (parameters != null)
                    {
                        foreach (SqlParameter p in parameters) cmd.Parameters.Add(p);
                    }
                    adapter.Fill(ds);
                }
                catch (Exception ex)
                {
                    emsg = AppAcross.ErrorPrefix + ex.Message;
                }
                finally
                {
                    cmd.Parameters.Clear();
                }
            }

            return (ds, emsg);
        }

        public async Task<string> PutData(List<string> sSql, List<SqlParameter> parameters = null)
        {
            string result = string.Empty;
            SqlTransaction tran = null;

            using (SqlConnection conn = new SqlConnection(SqlConnString))
            using (SqlCommand cmd = new SqlCommand())
            {
                try
                {
                    await conn.OpenAsync();
                    tran = conn.BeginTransaction();
                    cmd.Connection = conn;
                    cmd.Transaction = tran;

                    foreach (string sql in sSql)
                    {
                        if (string.IsNullOrWhiteSpace(sql)) continue;

                        cmd.CommandText = sql;
                        cmd.Parameters.Clear();
                        if (parameters != null)
                        {
                            foreach (SqlParameter p in parameters) cmd.Parameters.Add(p);
                        }

                        await cmd.ExecuteNonQueryAsync();
                    }

                    tran.Commit();
                }
                catch (Exception ex)
                {
                    try { if (tran != null) tran.Rollback(); } catch { }
                    result = AppAcross.ErrorPrefix + ex.Message;
                }
                finally
                {
                    cmd.Parameters.Clear();
                }
            }

            return result;
        }
    }
}
