using System.Text.Json.Serialization;

namespace Experience2Notion.Models.Notions.Blocks;

// Notion の type は各ブロックの Type で出力し、派生型の登録には識別子を指定しない。
[JsonDerivedType(typeof(ParagraphBlock))]
[JsonDerivedType(typeof(ImageBlock))]
public abstract class BlockBase
{
    [JsonPropertyName("object")]
    public string Object { get; set; } = "block";

    [JsonPropertyName("type")]
    public abstract string Type { get; set; }
}
