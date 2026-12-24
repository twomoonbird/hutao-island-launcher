// Copyright (c) Snap Hutao RP and hutao-island-launcher contributors.
// Licensed under the MIT license.

using System.Text.Json.Serialization.Metadata;

// Minimal stand-ins for application types whose real implementations pull in WinUI,
// localization resources or the complete set of generated JSON contexts.
namespace Snap.Hutao.Remastered.Core.ExceptionService
{
    internal static class HutaoException
    {
        public static void ThrowIf([DoesNotReturnIf(true)] bool condition, string message)
        {
            if (condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}

namespace Snap.Hutao.Remastered.Core.Text.Json
{
    internal static class JsonOptions
    {
        public static readonly JsonSerializerOptions Default = Create();

        private static JsonSerializerOptions Create()
        {
            JsonSerializerOptions options = JsonWireOptions.Create();
            options.TypeInfoResolver = new DefaultJsonTypeInfoResolver();
            return options;
        }
    }
}
