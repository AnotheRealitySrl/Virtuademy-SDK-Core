using System;
using System.Globalization;

using Newtonsoft.Json;

using UnityEngine;

namespace Virtuademy.SDK.TenantConfiguration
{
    /// <summary>
    /// The tenant-environment is in downtime (ADR 0087): the operator has set a state that says the
    /// service is stopped or locked while a release window, a support intervention or an unplanned
    /// stop goes on. It reaches a client two ways: as the optional <c>downtime</c> object of
    /// <c>GET /manage/apps/tenant/config-public</c> (<see cref="TenantPublicConfig.Downtime"/>), and as
    /// the JSON body of the <c>503</c> a tenant API answers while the state is on
    /// (<see cref="TryParseApiError"/>).
    /// </summary>
    /// <remarks>
    /// The public object also carries <c>bypassHash</c> (the hash of the web smoke-test code). Unity
    /// has no use for it, so it is not read: the field stays on the wire and is ignored here.
    /// </remarks>
    [Serializable, JsonObject(MemberSerialization.Fields)]
    public class TenantDowntime
    {
        /// <summary>The code a tenant API puts in the body of its <c>503</c> while the state is on.</summary>
        public const string ApiErrorCode = "downtime";

        [SerializeField] private string kind;
        [SerializeField] private string until;

        public TenantDowntime()
        {
        }

        public TenantDowntime(string kind, DateTime? until)
        {
            this.kind = kind;
            this.until = until.HasValue ? ToUtc(until.Value).ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture) : null;
        }

        /// <summary>
        /// Why the tenant-environment is down: <c>release</c>, <c>support</c> or <c>incident</c>. The list grows by a
        /// migration, so an unknown value is kept as it came. Null when the answer carried none.
        /// </summary>
        public string Kind => string.IsNullOrWhiteSpace(kind) ? null : kind.Trim();

        /// <summary>
        /// When the operator expects the service back, in UTC. Null when the operator gave no time. It can be in
        /// the past: time never clears the state, so a past value means "try again later".
        /// </summary>
        public DateTime? Until => ParseUtc(until);

        /// <summary>
        /// Reads the body of a tenant API's <c>503</c> (<c>{ "code": "downtime", "kind": ..., "until": ... }</c>).
        /// Pure: no logging, no event. False, with a null result, when the body is empty, is not JSON, or its
        /// <c>code</c> is not <c>downtime</c> (a 503 of another cause, a proxy's HTML page).
        /// </summary>
        public static bool TryParseApiError(string body, out TenantDowntime downtime)
        {
            downtime = null;

            if (string.IsNullOrWhiteSpace(body))
            {
                return false;
            }

            ApiErrorBody parsed;
            try
            {
                parsed = JsonConvert.DeserializeObject<ApiErrorBody>(body);
            }
            catch (JsonException)
            {
                return false;
            }

            if (parsed == null || !string.Equals(parsed.Code, ApiErrorCode, StringComparison.Ordinal))
            {
                return false;
            }

            downtime = new TenantDowntime { kind = parsed.Kind, until = parsed.Until };
            return true;
        }

        // The wire value is an ISO-8601 instant in UTC ("...Z"), kept as the text it arrived in so that no reader
        // setting (a date parse handling, a time zone handling) can change it on the way in. An unreadable value
        // is no time at all, never an exception: the state is what matters, not its end.
        private static DateTime? ParseUtc(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            return DateTime.TryParse(text, CultureInfo.InvariantCulture,
                       DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime parsed)
                ? DateTime.SpecifyKind(parsed, DateTimeKind.Utc)
                : null;
        }

        private static DateTime ToUtc(DateTime value)
        {
            switch (value.Kind)
            {
                case DateTimeKind.Utc:
                    return value;
                case DateTimeKind.Local:
                    return value.ToUniversalTime();
                default:
                    return DateTime.SpecifyKind(value, DateTimeKind.Utc);
            }
        }

        [JsonObject(MemberSerialization.OptIn)]
        private class ApiErrorBody
        {
            [JsonProperty("code")] public string Code;
            [JsonProperty("kind")] public string Kind;
            [JsonProperty("until")] public string Until;
        }
    }
}
