namespace ScientificClinics.Application.Security
{
    /// <summary>
    /// Result of a state-changing service call: first "was the caller allowed" (<see cref="Access"/>), then
    /// "did it work" (<see cref="Succeeded"/>). <see cref="Message"/> is an optional Arabic text the controller
    /// may show instead of its default message (for example "already closed").
    /// </summary>
    public sealed class ActionOutcome
    {
        private ActionOutcome(AccessResult access, bool succeeded, string? message)
        {
            Access = access;
            Succeeded = succeeded;
            Message = message;
        }

        public AccessResult Access { get; }

        public bool Succeeded { get; }

        public string? Message { get; }

        /// <summary>True when the caller was refused (not found or not allowed); nothing was changed.</summary>
        public bool IsDenied => Access != AccessResult.Ok;

        public static ActionOutcome Success(string? message = null) => new(AccessResult.Ok, true, message);

        public static ActionOutcome Failure(string? message = null) => new(AccessResult.Ok, false, message);

        public static ActionOutcome NotFound() => new(AccessResult.NotFound, false, null);

        public static ActionOutcome Forbidden() => new(AccessResult.Forbidden, false, null);

        /// <summary>Turns a failed access check into an outcome (use only when <paramref name="access"/> is not Ok).</summary>
        public static ActionOutcome FromAccess(AccessResult access) => new(access, false, null);
    }
}
