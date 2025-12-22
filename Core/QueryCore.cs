using AE.DapperWrapperCore.ConnectionFactory;
using AE.DapperWrapperCore.Core.Interfaces;
using AE.OperationResultLibrary.Core;
using Dapper;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace AE.DapperWrapperCore.Core
{
    public abstract class QueryCore:IQueryCore
    {
        protected readonly IDbConnectionFactory _connectionFactory;

        protected QueryCore(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }
        
        /// <summary>
        /// Executes the specified SQL query asynchronously and returns the result as a collection of objects of type T.
        /// </summary>
        /// <typeparam name="T">The type of the objects to return for each row in the query result.</typeparam>
        /// <param name="sql">The SQL query to execute. Must be a valid query string for the underlying database.</param>
        /// <param name="parameters">The parameters to use with the SQL query, or null if the query does not require parameters.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains an OperationResult with a
        /// collection of objects of type T returned by the query.</returns>
        public virtual Task<OperationResult<IEnumerable<T>>> ExecuteQueryAsync<T>(string sql, DynamicParameters? parameters = null) =>  ExecuteQueryInternalAsync(connection => connection.QueryAsync<T>(sql, parameters));

        /// <summary>
        /// Executes the specified SQL query asynchronously and maps each result to a value of type TResult.
        /// </summary>
        /// <typeparam name="T">The type to which each row of the query result is initially mapped.</typeparam>
        /// <typeparam name="TResult">The type to which each result is projected using the mapping function.</typeparam>
        /// <param name="sql">The SQL query to execute against the database.</param>
        /// <param name="parameters">The parameters to use with the SQL query. Can be null if the query does not require parameters.</param>
        /// <param name="map">A function that maps each result of type T to a value of type TResult.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains an OperationResult with an
        /// enumerable of mapped TResult values if the query succeeds; otherwise, contains error information.</returns>
        public virtual async Task<OperationResult<IEnumerable<TResult>>> ExecuteQueryAsync<T,TResult>(string sql, DynamicParameters? parameters, Func<T, TResult> map)
        {
            var result = await ExecuteQueryInternalAsync(connection => connection.QueryAsync<T>(sql, parameters));
            if (!result.IsSuccess || result.IsNullOrEmpty) 
                return new OperationResult<IEnumerable<TResult>>(null, result.ResponseText, result.Value);

            return new OperationResult<IEnumerable<TResult>>(result.Item1.Select(map).ToList(),"Success",
            ResponseValue.Success);
        } 

        /// <summary>
        /// Executes a SQL query that performs a join between two result sets and maps the results to a sequence of
        /// objects of type TResult asynchronously.
        /// </summary>
        /// <remarks>Use this method to perform multi-mapping queries where the result of a join needs to
        /// be projected into custom objects. The mapping function is called for each row in the result set. The splitOn
        /// parameter should match the column name where the join occurs in the result set to ensure correct
        /// mapping.</remarks>
        /// <typeparam name="T1">The type of the first object in the join result set.</typeparam>
        /// <typeparam name="T2">The type of the second object in the join result set.</typeparam>
        /// <typeparam name="TResult">The type of the object returned by the mapping function for each joined record.</typeparam>
        /// <param name="sql">The SQL query to execute. The query should be written to return columns for both T1 and T2 entities.</param>
        /// <param name="parameters">The parameters to pass to the SQL query. Can be null if the query does not require parameters.</param>
        /// <param name="map">A function that maps each pair of T1 and T2 objects from the result set to a TResult object.</param>
        /// <param name="splitOn">The column name at which to split the result set to map to T1 and T2. This indicates where the mapping from
        /// T1 to T2 should occur in the result.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains an OperationResult with a
        /// sequence of TResult objects representing the joined and mapped records.</returns>
        public virtual  Task<OperationResult<IEnumerable<TResult>>> ExecuteJoinAsync<T1, T2, TResult>(string sql, DynamicParameters parameters, Func<T1, T2, TResult> map, string splitOn) => ExecuteQueryInternalAsync(connection => connection.QueryAsync(sql, map, parameters, splitOn: splitOn));

        /// <summary>
        /// Executes a SQL query that performs a multi-table join and asynchronously maps the result to a sequence of
        /// objects of type TResult.
        /// </summary>
        /// <remarks>Use this method to execute queries that join three tables and require custom mapping
        /// of the result set to a single object per row. The mapping function is called for each row in the result set.
        /// The splitOn parameter should match the column name where the result set should be split to map to the
        /// different types.</remarks>
        /// <typeparam name="T1">The type of the first object to map from each row of the result set.</typeparam>
        /// <typeparam name="T2">The type of the second object to map from each row of the result set.</typeparam>
        /// <typeparam name="T3">The type of the third object to map from each row of the result set.</typeparam>
        /// <typeparam name="TResult">The type of the object returned by the mapping function for each row.</typeparam>
        /// <param name="sql">The SQL query string to execute. The query should perform the desired join and select the required columns.</param>
        /// <param name="parameters">The parameters to pass to the SQL query. Can be null if the query does not require parameters.</param>
        /// <param name="map">A function that maps the results of each joined row, taking one instance of each of T1, T2, and T3, and
        /// returning a TResult object.</param>
        /// <param name="splitOn">The column name at which to split the result set to map to the different types. Used to determine where each
        /// object mapping starts in the result row.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains an OperationResult with a
        /// sequence of TResult objects mapped from the joined query results.</returns>
        public virtual Task<OperationResult<IEnumerable<TResult>>> ExecuteJoinAsync<T1, T2, T3, TResult>(string sql, DynamicParameters parameters, Func<T1, T2, T3, TResult> map, string splitOn) => ExecuteQueryInternalAsync(connection => connection.QueryAsync(sql, map, parameters, splitOn: splitOn));

        /// <summary>
        /// Executes an asynchronous multi-table join query and maps the result to a sequence of objects of type
        /// TResult.
        /// </summary>
        /// <remarks>Use this method to execute SQL queries that join four tables and require mapping the
        /// results into a custom object. The mapping function should match the order and types of the joined entities
        /// as returned by the query. The splitOn parameter should correspond to the column names where the result set
        /// should be split for mapping.</remarks>
        /// <typeparam name="T1">The type of the first object to map from each row of the result set.</typeparam>
        /// <typeparam name="T2">The type of the second object to map from each row of the result set.</typeparam>
        /// <typeparam name="T3">The type of the third object to map from each row of the result set.</typeparam>
        /// <typeparam name="T4">The type of the fourth object to map from each row of the result set.</typeparam>
        /// <typeparam name="TResult">The type of the result object returned for each row after mapping.</typeparam>
        /// <param name="sql">The SQL query string to execute. The query should perform a join that returns columns for all mapped types.</param>
        /// <param name="parameters">The parameters to pass to the SQL query. Can be null if the query does not require parameters.</param>
        /// <param name="map">A function that maps the results of each joined row to an instance of TResult. Receives one parameter for
        /// each mapped type.</param>
        /// <param name="splitOn">The column name at which to split the result set to map to the different types. Used to determine how the
        /// result is split among T1, T2, T3, and T4.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains an OperationResult with a
        /// sequence of mapped TResult objects.</returns>
        public virtual Task<OperationResult<IEnumerable<TResult>>> ExecuteJoinAsyncQueryAsync<T1, T2, T3, T4, TResult>(string sql, DynamicParameters parameters, Func<T1, T2, T3, T4, TResult> map, string splitOn) => ExecuteQueryInternalAsync(connection => connection.QueryAsync(sql, map, parameters, splitOn: splitOn));


        /// <summary>
        /// Executes a SQL query that returns multiple result sets and asynchronously maps each result set to a
        /// collection of the specified types.
        /// </summary>
        /// <remarks>If the query does not return two result sets, or if mapping fails, the returned
        /// OperationResult will indicate failure. The method uses asynchronous database access and should be awaited to
        /// avoid blocking the calling thread.</remarks>
        /// <typeparam name="T1">The type to which the first result set will be mapped.</typeparam>
        /// <typeparam name="T2">The type to which the second result set will be mapped.</typeparam>
        /// <param name="sql">The SQL query to execute. The query must return two result sets, each compatible with the specified types.</param>
        /// <param name="parameters">The parameters to pass to the SQL query, or null if no parameters are required.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains an OperationResult with the
        /// mapped collections from each result set.</returns>
        public virtual async Task<OperationResult<IEnumerable<T1>, IEnumerable<T2>>> ExecuteMultiQueryAsync<T1, T2>(string sql,DynamicParameters? parameters = null)
        {
            try
            {
                using var connection = _connectionFactory.CreateConnection();
                using var multi = await connection.QueryMultipleAsync(sql, parameters);

                var first = multi.Read<T1>().ToList();
                var second = multi.Read<T2>().ToList();

                return new OperationResult<IEnumerable<T1>, IEnumerable<T2>>(first, second, "No exceptions", ResponseValue.Success);
            }
            catch (Exception ex)
            {
                return new OperationResult<IEnumerable<T1>, IEnumerable<T2>>(null, null, "No exceptions", ResponseValue.Failed);
            }
        }

        /// <summary>
        /// Executes a SQL query that returns multiple result sets and asynchronously maps each set to a specified type.
        /// </summary>
        /// <remarks>The method expects the SQL query to return exactly three result sets. If an exception
        /// occurs during execution, the result sets in the OperationResult will be null.</remarks>
        /// <typeparam name="T1">The type to which the first result set will be mapped.</typeparam>
        /// <typeparam name="T2">The type to which the second result set will be mapped.</typeparam>
        /// <typeparam name="T3">The type to which the third result set will be mapped.</typeparam>
        /// <param name="sql">The SQL query to execute. Must return three result sets in the order corresponding to the specified types.</param>
        /// <param name="parameters">The parameters to pass to the SQL query, or null if no parameters are required.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains an OperationResult with the
        /// mapped result sets for each type.</returns>
        public virtual async Task<OperationResult<IEnumerable<T1>, IEnumerable<T2>, IEnumerable<T3>>> ExecuteQueryMultipleAsync<T1, T2, T3>( string sql, DynamicParameters? parameters = null)
        {
            try
            {
                using var connection = _connectionFactory.CreateConnection();
                using var multi = await connection.QueryMultipleAsync(sql, parameters);

                var first = multi.Read<T1>().ToList();
                var second = multi.Read<T2>().ToList();
                var third = multi.Read<T3>().ToList();

                return new OperationResult<IEnumerable<T1>, IEnumerable<T2>, IEnumerable<T3>>(first, second, third,"No exceptions", ResponseValue.Success);
            }
            catch (Exception ex)
            {
                return new OperationResult<IEnumerable<T1>, IEnumerable<T2>, IEnumerable<T3>>(null, null, null, "No exceptions", ResponseValue.Success);
            }
        }
        private async Task<OperationResult<IEnumerable<TResult>>> ExecuteQueryInternalAsync<TResult>(Func<IDbConnection, Task<IEnumerable<TResult>>> queryFunc)
        {
            try
            {
                using var connection = _connectionFactory.CreateConnection();
                var list = (await queryFunc(connection)).ToList();
                return new OperationResult<IEnumerable<TResult>>(list,"No exceptions",ResponseValue.Success);
            }
            catch (Exception ex)
            {
                return new OperationResult<IEnumerable<TResult>>(null, ex.Message, ResponseValue.Failed);
            }
        }
    }
}
