using Microsoft.Data.Sqlite;

namespace RagMetierDemo;

public static class DemoDatabase
{
    public const string ConnectionString = "Data Source=rag-metier-demo.db";

    public static async Task InitializeAsync()
    {
        if (File.Exists("rag-metier-demo.db"))
        {
            File.Delete("rag-metier-demo.db");
        }

        await using var connection = new SqliteConnection(ConnectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE DocumentChunks (
                Id TEXT PRIMARY KEY,
                Title TEXT NOT NULL,
                Content TEXT NOT NULL,
                Domain TEXT NOT NULL,
                ProductReference TEXT NOT NULL,
                Version TEXT NOT NULL,
                Status TEXT NOT NULL,
                SourceType TEXT NOT NULL,
                EffectiveDate TEXT NOT NULL,
                Keywords TEXT NOT NULL
            );

            CREATE TABLE Products (
                ProductReference TEXT PRIMARY KEY,
                Name TEXT NOT NULL,
                Status TEXT NOT NULL,
                Material TEXT NOT NULL,
                Treatment TEXT NOT NULL,
                QualityProcedureId TEXT NOT NULL,
                Notes TEXT NOT NULL
            );
            """;
        await command.ExecuteNonQueryAsync();

        await InsertDocumentsAsync(connection);
        await InsertProductsAsync(connection);
    }

    private static async Task InsertDocumentsAsync(SqliteConnection connection)
    {
        var docs = new[]
        {
            new DocumentChunk(
                "DOC-001",
                "Contrôle général des pièces mécaniques",
                "Cette note décrit un contrôle visuel général des pièces mécaniques. Elle ne couvre pas les engrenages traités thermiquement et ne fournit aucune tolérance GX-900.",
                "industrie",
                "GENERAL",
                "2024",
                "valide",
                "note",
                new DateOnly(2024, 1, 1),
                ["contrôle", "qualité", "mécanique"]),

            new DocumentChunk(
                "DOC-002",
                "Procédure CQ-HT-42 pour engrenages GX-900",
                "Pour un engrenage GX-900 après traitement thermique HT-42, appliquer la procédure CQ-HT-42 : contrôle dimensionnel, mesure de dureté, inspection de denture et validation par responsable qualité.",
                "engrenage",
                "GX-900",
                "2026",
                "valide",
                "procédure",
                new DateOnly(2026, 1, 1),
                ["GX-900", "HT-42", "CQ-HT-42", "contrôle", "qualité", "denture"]),

            new DocumentChunk(
                "DOC-003",
                "Ancienne procédure GX-900 avant révision",
                "Ancienne procédure de contrôle GX-900. Cette version a été remplacée au 1er janvier 2026 et ne doit plus être utilisée pour les lots actuels.",
                "engrenage",
                "GX-900",
                "2025",
                "archivé",
                "procédure",
                new DateOnly(2025, 1, 1),
                ["GX-900", "contrôle", "ancien", "archivé"]),

            new DocumentChunk(
                "DOC-004",
                "Traitement thermique des arbres de transmission",
                "Cette procédure concerne les arbres de transmission AT-110. Elle mentionne le traitement thermique HT-42, mais ne concerne pas les engrenages GX-900.",
                "transmission",
                "AT-110",
                "2026",
                "valide",
                "procédure",
                new DateOnly(2026, 1, 1),
                ["HT-42", "contrôle", "transmission"]),

            new DocumentChunk(
                "DOC-005",
                "Politique commerciale de retour standard",
                "Ce document présente les principes généraux de retour commercial avant montage. Il ne couvre pas les engrenages déjà montés chez le client.",
                "commercial",
                "GENERAL",
                "2026",
                "brouillon",
                "politique",
                new DateOnly(2026, 2, 1),
                ["retour", "commercial", "client"]),

            new DocumentChunk(
                "DOC-006",
                "Guide marketing gamme GX",
                "Document marketing décrivant les avantages généraux de la gamme GX. Ce document ne doit pas être utilisé comme source de procédure qualité.",
                "marketing",
                "GX-900",
                "2026",
                "valide",
                "marketing",
                new DateOnly(2026, 1, 15),
                ["GX-900", "gamme", "marketing"])
        };

        foreach (var doc in docs)
        {
            var command = connection.CreateCommand();
            command.CommandText = """
                INSERT INTO DocumentChunks VALUES ($id, $title, $content, $domain, $product, $version, $status, $sourceType, $effectiveDate, $keywords)
                """;
            command.Parameters.AddWithValue("$id", doc.Id);
            command.Parameters.AddWithValue("$title", doc.Title);
            command.Parameters.AddWithValue("$content", doc.Content);
            command.Parameters.AddWithValue("$domain", doc.Domain);
            command.Parameters.AddWithValue("$product", doc.ProductReference);
            command.Parameters.AddWithValue("$version", doc.Version);
            command.Parameters.AddWithValue("$status", doc.Status);
            command.Parameters.AddWithValue("$sourceType", doc.SourceType);
            command.Parameters.AddWithValue("$effectiveDate", doc.EffectiveDate.ToString("O"));
            command.Parameters.AddWithValue("$keywords", string.Join('|', doc.Keywords));
            await command.ExecuteNonQueryAsync();
        }
    }

    private static async Task InsertProductsAsync(SqliteConnection connection)
    {
        var products = new[]
        {
            new ProductFact("GX-900", "Engrenage renforcé GX-900", "actif", "acier 42CrMo4", "HT-42", "CQ-HT-42", "Produit sous contrôle qualité renforcé."),
            new ProductFact("GX-700", "Engrenage GX-700", "actif", "acier C45", "HT-21", "CQ-STD-12", "Produit standard."),
            new ProductFact("GX-100", "Ancien engrenage GX-100", "retiré", "acier C45", "HT-12", "CQ-OLD-01", "Produit retiré du catalogue.")
        };

        foreach (var p in products)
        {
            var command = connection.CreateCommand();
            command.CommandText = "INSERT INTO Products VALUES ($ref, $name, $status, $material, $treatment, $procedure, $notes)";
            command.Parameters.AddWithValue("$ref", p.ProductReference);
            command.Parameters.AddWithValue("$name", p.Name);
            command.Parameters.AddWithValue("$status", p.Status);
            command.Parameters.AddWithValue("$material", p.Material);
            command.Parameters.AddWithValue("$treatment", p.Treatment);
            command.Parameters.AddWithValue("$procedure", p.QualityProcedureId);
            command.Parameters.AddWithValue("$notes", p.Notes);
            await command.ExecuteNonQueryAsync();
        }
    }
}
