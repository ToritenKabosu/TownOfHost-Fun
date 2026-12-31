using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace TownOfHost;

public static class RegexHelper
{
    private static readonly ConcurrentDictionary<string, Regex> Cache = new();
    public static Regex GetRegex(string pattern) => Cache.GetOrAdd(pattern, p => new(pattern));
}
