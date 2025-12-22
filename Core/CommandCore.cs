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

       /// <summary>
       /// Inserts the specified model entity into the data store asynchronously. Uses automatic SQL generation, requires the model to decorate the class and properties according to the AE.DapperAttributes package.
       /// </summary>   
       /// <typeparam name="T">The type of the model entity to insert. Must be compatible with the SQL generator used by the implementation.</typeparam>
       /// <param name="model">The model entity to insert into the data store. Cannot be null.</param>
       /// <returns>A task that represents the asynchronous operation. The task result contains an OperationResult indicating
       /// whether the insert operation succeeded or failed.</returns>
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
        /// <summary>
        /// Asynchronously updates the specified model entity in the data store. Uses automatic SQL generation, requires the model to decorate the class and properties according to the AE.DapperAttributes package.
        /// </summary>
        /// <typeparam name="T">The type of the model entity to update.</typeparam>
        /// <param name="model">The model entity containing the updated values. Cannot be null.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains an OperationResult indicating
        /// the outcome of the update operation.</returns>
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
        /// <summary>
        /// Asynchronously deletes the specified model from the data store. Uses automatic SQL generation, requires the model to decorate the class and properties according to the AE.DapperAttributes package.
        /// </summary>
        /// <typeparam name="T">The type of the model to delete.</typeparam>
        /// <param name="model">The model instance to be deleted. Cannot be null.</param>
        /// <returns>A task that represents the asynchronous delete operation. The task result contains an OperationResult
        /// indicating whether the deletion was successful.</returns>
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

        /// <summary>
        /// Executes the specified SQL command asynchronously and returns the result of the operation. Does not use the automatic SQL generator that the other commands implment.
        /// </summary>
        /// <param name="sql">The SQL statement to execute. This can be any valid SQL command supported by the underlying database
        /// provider. Cannot be null or empty.</param>
        /// <param name="parameters">An optional set of parameters to be applied to the SQL statement. May be null if the command does not
        /// require parameters.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains an OperationResult indicating
        /// the outcome of the command execution.</returns>
        public virtual Task<OperationResult> ExecuteSql(string sql, DynamicParameters? parameters = null) => ExecuteNonQuery(sql, parameters);

        /// <summary>
        /// Internal execution command. Creates the connection and returns the appropriate `OperationResult` 
        ///  </summary>
        /// <param name="sql">The SQL statement to execute. This should be a non-query command such as INSERT, UPDATE, or DELETE. Cannot
        /// be null or empty.</param>
        /// <param name="parameters">The parameters to be applied to the SQL statement, or null if no parameters are required.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains an OperationResult indicating
        /// the outcome, including the number of affected records or an error message if the operation fails.</returns>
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
