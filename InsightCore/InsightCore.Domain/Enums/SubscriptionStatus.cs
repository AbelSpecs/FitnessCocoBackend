namespace InsightCore.Domain.Enums
{
    /// <summary>
    /// Estado del ciclo de vida de la suscripción de un entrenador.
    /// </summary>
    public enum SubscriptionStatus
    {
        Pending = 1,
        Active = 2,
        GracePeriod = 3,
        Expired = 4,
        Cancelled = 5
    }
}
