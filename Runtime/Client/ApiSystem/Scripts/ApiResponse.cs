using Newtonsoft.Json;


using System;

using UnityEngine;

using Virtuademy.SDK.TenantConfiguration;

using SPACS.Utilities;

namespace Virtuademy.SDK.Http
{
    [Serializable, JsonObject(MemberSerialization.Fields)]
    public class ApiResponse
    {
        [SerializeField] private int statusCode;
        [SerializeField] private string reasonPhrase;
        [SerializeField] int content;

        public bool IsSuccess { get => (statusCode >= 200) && (statusCode <= 299); }
        public long StatusCode { get => statusCode; private set => statusCode = (int)value; }
        public string ReasonPhrase { get => reasonPhrase; private set => reasonPhrase = value; }
        public int Content { get => content; set => content = value; }

        public ApiResponse(long statusCode, string reasonPhrase, string content)
        {
            StatusCode = statusCode;
            ReasonPhrase = reasonPhrase;
            Content = IsSuccess ? int.TryParse(content, out int value) ? value : -1 : -1;
        }
    }

    [Serializable]
    public class ApiResponse<T>
    {
        [SerializeField] private int statusCode;
        [SerializeField] private string reasonPhrase;
        [SerializeField] T content;

        public bool IsSuccess { get => (statusCode >= 200) && (statusCode <= 299); }
        public long StatusCode { get => statusCode; private set => statusCode = (int)value; }
        public string ReasonPhrase { get => reasonPhrase; private set => reasonPhrase = value; }
        public T Content { get => content; set => content = value; }

        public ApiResponse(long statusCode, string reasonPhrase, string content)
        {
            StatusCode = statusCode;
            if (!((statusCode >= 200) && (statusCode <= 299)))
            {
                ApiResponseError.Display(statusCode, content);
            }
            ReasonPhrase = reasonPhrase;
            if (typeof(T) == typeof(string))
            {
                Content = IsSuccess ? (T)(object)content : default;
            }
            else
            {
                Content = IsSuccess ? JsonConvert.DeserializeObject<T>(content) : default;
            }
        }
    }

    [Serializable]
    public class ApiResponseArray<T>
    {
        [SerializeField] private int statusCode;
        [SerializeField] private string reasonPhrase;
        [SerializeField] T[] content;
        [SerializeField] int totalCount;

        public bool IsSuccess { get => (statusCode >= 200) && (statusCode <= 299); }
        public long StatusCode { get => statusCode; private set => statusCode = (int)value; }
        public string ReasonPhrase { get => reasonPhrase; private set => reasonPhrase = value; }
        public T[] Content { get => content; private set => content = value; }
        public int TotalCount { get => totalCount; private set => totalCount = value; }

        public ApiResponseArray(long statusCode, string reasonPhrase, string content, int totalCount = -1)
        {
            StatusCode = statusCode;
            if (!((statusCode >= 200) && (statusCode <= 299)))
            {
                ApiResponseError.Display(statusCode, content);
            }
            ReasonPhrase = reasonPhrase;

            Content = IsSuccess ? JsonArrayHelper.FromJson<T>(content) : null;

            TotalCount = totalCount;
        }
    }
    [Serializable]
    public class ApiResponseSearch<T>
    {
        [SerializeField] private int statusCode;
        [SerializeField] private string reasonPhrase;
        [SerializeField] private ContentSearch content;

        public bool IsSuccess { get => (statusCode >= 200) && (statusCode <= 299); }
        public long StatusCode { get => statusCode; private set => statusCode = (int)value; }
        public string ReasonPhrase { get => reasonPhrase; private set => reasonPhrase = value; }
        public ContentSearch Content { get => content; set => content = value; }

        public ApiResponseSearch(long statusCode, string reasonPhrase, string content)
        {
            StatusCode = statusCode;
            if (!((statusCode >= 200) && (statusCode <= 299)))
            {
                ApiResponseError.Display(statusCode, content);
            }
            ReasonPhrase = reasonPhrase;
            Content = IsSuccess ? JsonConvert.DeserializeObject<ContentSearch>(content) : null;
        }
        [Serializable]
        public class ContentSearch
        {
            [SerializeField] private T[] data;
            [SerializeField] private int totalCount;
            [SerializeField] private int pageSize;
            [SerializeField] private int currentPage;
            [SerializeField] private string order;
            [SerializeField] private string dbOrder;
            [SerializeField] private string validationError;

            public T[] Data { get => data; set => data = value; }
            public int TotalCount { get => totalCount; set => totalCount = value; }
            public int PageSize { get => pageSize; set => pageSize = value; }
            public int CurrentPage { get => currentPage; set => currentPage = value; }
            public string Order { get => order; set => order = value; }
            public string DbOrder { get => dbOrder; set => dbOrder = value; }
            public string ValidationError { get => validationError; set => validationError = value; }
        }
    }

    [Serializable]
    [Newtonsoft.Json.JsonObject(Newtonsoft.Json.MemberSerialization.Fields)]
    public class ApiResponseError
    {
        private string type;
        private string title;
        private int status;
        private string traceId;

        public string Type { get => type; set => type = value; }
        public string Title { get => title; set => title = value; }
        public int Status { get => status; set => status = value; }
        public string TraceId { get => traceId; set => traceId = value; }

        public void DisplayError()
        {
            Debug.LogError(Title);
        }

        /// <summary>
        /// Raised when a tenant API answers <c>503</c> with the body <c>{ "code": "downtime", ... }</c> (ADR 0087): the
        /// tenant-environment is in downtime and the API is locked for this caller. The application shows its
        /// maintenance notice. Raised on the thread that built the response (the main thread for a Unity web
        /// request), after the error has been logged as before; a handler that throws does not break the caller.
        /// </summary>
        public static event Action<TenantDowntime> DowntimeDetected;

        /// <summary>
        /// Raises <see cref="DowntimeDetected"/> for a downtime learned another way than from a response body: a
        /// connection refused with no body (a WebSocket upgrade) followed by a fresh read of the public config
        /// that carries the state.
        /// </summary>
        public static void NotifyDowntime(TenantDowntime downtime)
        {
            if (downtime == null)
            {
                return;
            }

            try
            {
                DowntimeDetected?.Invoke(downtime);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        /// <summary>
        /// Logs the error a failed response carries, whatever its body is.
        /// </summary>
        /// <remarks>
        /// The response constructors used to deserialize every non-2xx body as a problem-details
        /// object. A body that is not JSON (the HTML page a proxy or a gateway answers 502 or 504
        /// with) threw from the constructor, so the caller got an exception instead of a failed
        /// response it could test; a body of <c>null</c> threw a NullReferenceException. Either
        /// way the status code was lost. Now the title is logged when there is one, a short excerpt
        /// of the body otherwise, and the response is built as usual.
        /// </remarks>
        public static void Display(long statusCode, string content)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                return;
            }

            LogError(statusCode, content);

            if (statusCode == 503 && TenantDowntime.TryParseApiError(content, out TenantDowntime downtime))
            {
                NotifyDowntime(downtime);
            }
        }

        private static void LogError(long statusCode, string content)
        {
            ApiResponseError error = null;
            try
            {
                error = JsonConvert.DeserializeObject<ApiResponseError>(content);
            }
            catch (JsonException)
            {
                // Not JSON: fall through to the excerpt.
            }

            if (!string.IsNullOrEmpty(error?.Title))
            {
                error.DisplayError();
                return;
            }

            const int excerptLength = 200;
            string excerpt = content.Length > excerptLength ? content.Substring(0, excerptLength) + "..." : content;
            Debug.LogError($"HTTP {statusCode}: {excerpt}");
        }
    }
}