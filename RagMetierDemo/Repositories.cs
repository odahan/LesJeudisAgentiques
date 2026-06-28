using Microsoft.Data.Sqlite;

namespace RagMetierDemo;

public sealed class DocumentRepository(string connectionString)
{
    public async Task<IReadOnlyList<DocumentChunk>> LoadAllAsync()
    {
        var result = new List<DocumentChunk>();
        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM DocumentChunks";

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            result.Add(new DocumentChunk(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5),
                reader.GetString(6),
                reader.GetString(7),
                DateOnly.Parse(reader.GetString(8)),
                reader.GetString(9).Split('|', StringSplitOptions.RemoveEmptyEntries)));
        }

        return result;
    }
}

public sealed class ProductRepository(string connectionString)
{
    public async Task<ProductFact?> FindProductAsync(string productReference)
    {
        if (string.IsNullOrWhiteSpace(productReference))
        {
            return null;
        }

        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM Products WHERE ProductReference = $ref";
        command.Parameters.AddWithValue("$ref", productReference);

        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return null;
        }

        return new ProductFact(
            reader.GetString(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetString(4),
            reader.GetString(5),
            reader.GetString(6));
    }
}
