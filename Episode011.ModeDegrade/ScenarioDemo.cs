namespace Episode011.ModeDegrade;

/// <summary>
/// Scénarios pilotés depuis le menu console.
/// Ils permettent de démontrer le comportement sans dépendre d'une vraie panne.
/// </summary>
public enum ScenarioDemo
{
    Nominal = 1,
    TimeoutSimule = 2,
    OllamaIndisponibleSimule = 3,
    SortieInvalideSimulee = 4,
    FallbackDirect = 5
}
