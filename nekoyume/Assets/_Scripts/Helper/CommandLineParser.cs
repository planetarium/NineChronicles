using CommandLine;
using CommandLine.Text;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Nekoyume.Helper
{
    public static class CommandLineParser
    {
        public static T GetCommandLineOptions<T>() where T : class
        {
            var args = Environment.GetCommandLineArgs();

            // args may contain the raw private key, either as
            // "--private-key={key}" or as two tokens ("--private-key" "{key}").
            // Redact the value itself; filtering only tokens that contain
            // "private" leaks the separate value token.
            var argsString = string.Join(" ", RedactArgs(args));
            NcDebug.Log($"[CommandLineParser] GetCommandLineOptions<{typeof(T).Name}> invoked" +
                $" with {argsString}");

            var parser = new Parser(with => with.IgnoreUnknownArguments = true);
            var result = parser.ParseArguments<T>(args);
            if (result.Tag == ParserResultType.Parsed)
            {
                return ((Parsed<T>)result).Value;
            }

            result.WithNotParsed(_ => NcDebug.Log(HelpText.AutoBuild(result)));
            return null;
        }

        private static IEnumerable<string> RedactArgs(string[] args)
        {
            for (var i = 0; i < args.Length; i++)
            {
                var arg = args[i];
                if (arg.Equals("--private-key", StringComparison.OrdinalIgnoreCase))
                {
                    yield return arg;
                    if (i + 1 < args.Length)
                    {
                        yield return "<redacted>";
                        i++;
                    }

                    continue;
                }

                if (arg.StartsWith("--private-key=", StringComparison.OrdinalIgnoreCase))
                {
                    yield return "--private-key=<redacted>";
                    continue;
                }

                if (arg.Equals("--private-key-stdin", StringComparison.OrdinalIgnoreCase))
                {
                    yield return arg;
                    continue;
                }

                if (arg.IndexOf("private", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    yield return "<redacted>";
                    continue;
                }

                yield return arg;
            }
        }
    }
}
