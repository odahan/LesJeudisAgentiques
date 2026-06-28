namespace PromptOnlyVsControlledAgent;

// Règles métier déterministes.
// Ces règles ne doivent pas vivre uniquement dans un prompt.
public static class RefundPolicy
{
    public const decimal AutoApprovalLimit = 100m;
    public const decimal ManualReviewLimit = 500m;
}
