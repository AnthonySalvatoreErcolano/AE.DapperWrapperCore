using AE.DapperWrapperCore.ConnectionFactory;
using AE.DapperWrapperCore.Core.Interfaces;
using AE.OperationResultLibrary.Core;
using Dapper;
using DapperWrapper.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace AE.DapperWrapperCore.Core
{
    internal class CommandCore:ICommandCore    
        
    {
        protected readonly IDbConnectionFactory _connectionFactory;

        protected CommandCore(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public virtual async Task<OperationResult> InsertAsync<T>(T model)
        {
            try
            {
                var (sql, parameters) = SqlGenerator.GenerateInsert(model);
                return await ExecuteNonQuery(sql, parameters);
            }
            catch (Exception ex)
            {
                return new OperationResult(ex.Message,ResponseValue.Failed);
            }
        }

        public virtual async Task<OperationResult> UpdateAsync<T>(T model)
        {
            try
            {
                var (sql, parameters) = SqlGenerator.GenerateUpdate(model);
                return await ExecuteNonQuery(sql, parameters);
            }
            catch (Exception ex)
            {
                return new OperationResult(ex.Message, ResponseValue.Failed);
            }
        }

        public virtual async Task<OperationResult> DeleteAsync<T>(T model)
        {
            try
            {
                var (sql, parameters) = SqlGenerator.GenerateDelete(model);
                return await ExecuteNonQuery(sql, parameters);
            }
            catch (Exception ex)
            {
                return new OperationResult(ex.Message, ResponseValue.Failed);
            }
        }

        public virtual Task<OperationResult> ExecuteSql(string sql, DynamicParameters? parameters = null) => ExecuteNonQuery(sql, parameters);

        private async Task<OperationResult> ExecuteNonQuery(string sql, DynamicParameters? parameters = null)
        {
            try
            {
                using var connection = _connectionFactory.CreateConnection();
                var rows = await connection.ExecuteAsync(sql, parameters);

                if (rows > 0)
                    return new OperationResult($"{rows} record(s) affected.", ResponseValue.Success);

                return new OperationResult("No rows affected.", ResponseValue.NotFound);
            }
            catch (Exception ex)
            {
                return new OperationResult(ex.Message,ResponseValue.Failed);
            }
        }
    }
}
