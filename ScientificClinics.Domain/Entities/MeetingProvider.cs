namespace ScientificClinics.Domain.Entities
{
    /// <summary>How the consultation happens. Stored as int: never renumber.</summary>
    public enum MeetingProvider
    {
        None = 0,
        External = 1,   // a Zoom or Google Meet link
        Agora = 2       // the built-in room
    }
}
