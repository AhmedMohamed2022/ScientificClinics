namespace ScientificClinics.Application.Security
{
    /// <summary>
    /// Who is performing an action. Controllers build it from the signed-in user (never from a form field) and
    /// pass it to the services, so the ownership / role checks live in the services and cannot be skipped by a
    /// controller that forgets them.
    /// </summary>
    public sealed record Actor(string? UserId, bool IsAdmin)
    {
        /// <summary>True when a real user id is present (an anonymous caller has none).</summary>
        public bool IsSignedIn => !string.IsNullOrEmpty(UserId);

        /// <summary>True when this actor is the user with the given id. Always false for an anonymous actor.</summary>
        public bool Is(string? userId) =>
            IsSignedIn && string.Equals(UserId, userId, StringComparison.Ordinal);
    }
}
