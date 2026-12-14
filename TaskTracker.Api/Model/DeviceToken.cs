namespace TaskTracker.Api.Model
{
    /// <summary>
    /// A phone that is signed in. The phone keeps the secret; only its SHA-256 is stored, so it can't be read back.
    /// </summary>
    public class DeviceToken
    {
        public int Id { get; set; }

        public required string UserId { get; set; }

        public required byte[] TokenHash { get; set; }

        /// <summary>The account's security stamp at sign-in. When the account's stamp moves on, the token is void.</summary>
        public required string SecurityStamp { get; set; }

        // Wall-clock times in the server's time zone, like the tasks' history.
        public DateTime CreatedAt { get; set; }

        public DateTime LastUsedAt { get; set; }
    }
}
