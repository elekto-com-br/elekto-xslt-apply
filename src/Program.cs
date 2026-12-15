// Copyright (c) 2012-2026 Elekto Produtos Financeiros. Licensed under the MIT License.
// See the LICENSE file for the full license text.

using System.Globalization;

namespace Elekto.XsltApply;

internal static class Program
{
    private static int Main(string[] args)
    {
        // Without an explicit culture, parsing, formatting and interpolation use the invariant one on every thread,
        // whatever the machine's
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

        return CommandLine.Run(args, Console.Out, Console.Error);
    }
}
