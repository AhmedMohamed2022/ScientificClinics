namespace ScientificClinics.Domain.Entities
{
    /// <summary>Where the money of one booking is. Stored as int: never renumber.</summary>
    public enum MoneyState
    {
        None = 0,      // nothing was taken (bookings made before holds existed, or nothing left to return)
        Held = 1,      // in the patient's HoldingBalance
        Released = 2,  // paid to the provider
        Returned = 3,  // hold given back to the patient
        Refunded = 4   // paid to the provider, then moved back to the patient by an admin
    }
}
