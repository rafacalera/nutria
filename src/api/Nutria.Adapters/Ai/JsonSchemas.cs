using System.Text.Json;

namespace Nutria.Adapters.Ai;

internal static class JsonSchemas
{
    public const string FoodItem =
        """
        {
          "type": "object",
          "properties": {
            "foodCode": { "type": "string" },
            "measure": { "type": "string" },
            "quantity": { "type": "number" }
          },
          "required": ["foodCode", "measure", "quantity"],
          "additionalProperties": false
        }
        """;

    public static JsonElement Parse(string schema) => JsonElement.Parse(schema);
}
