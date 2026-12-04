using System.Text.Json;

namespace OrderSystem.Messaging;

public static class MessagingJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);
}