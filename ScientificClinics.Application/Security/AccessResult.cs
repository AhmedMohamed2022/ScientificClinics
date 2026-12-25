namespace ScientificClinics.Application.Security
{
    /// <summary>
    /// Outcome of an ownership / role check made inside a service.
    /// Controllers map it to HTTP: NotFound -> 404, Forbidden -> 403 (the AccessDenied page).
    /// </summary>
    public enum AccessResult
    {
        Ok = 0,
        NotFound = 1,
        Forbidden = 2
    }
}
