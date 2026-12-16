//
// Qutum 10 Compiler
// Copyright 2008-2027 Qianyan Cai
// Under the terms of the GNU General Public License version 3
// http://qutum.com  http://qutum.cn
//
namespace qutum.syntax;

public static partial class Dumper
{
	public static K Lek(Kord o)
	{
		if (ordins == null) {
			var s = new K[256];
			foreach (var k in Enum.GetValues<K>())
				if (k.IsKind() || k.IsSingle())
					s[k.Ordin()] = k;
			s[default] = default;
			ordins = s;
		}
		return ordins[o];
	}
	private static K[] ordins;
}

public partial class Lexier
{
	public string Dump(bool all = true, bool hex = false)
	{
		if (dump)
			using (var env = EnvWriter.Use())
				env.WriteLine($"{nameof(LexierGet)}: {string.Join(" ",
					G.lexs.Select(t => t.Dump(null)))}");
		return string.Join(" ",
			(!all ? (IEnumerable<Lexi<K>>)lexs.Jot((Lexix.l, to, ..)) :
				(errs ?? []).Concat(lexs.Jot((Lexix.l, lexs.via))).Concat(blanks ?? []).OrderBy(l => l.j.on))
			.Select(l => l.Dump(hex ? DumpsHex : Dumps)).ToArray());
	}

	public static string Dumps(object d)
		=> d is IEnumerable<object> s ? string.Join(',', s) + ","
			: d?.ToString() ?? "";

	public static string DumpsHex(object d)
	{
		if (d is int i) return i.ToString("x8");
		if (d is not float f) return Dumps(d);
		var b = BitConverter.SingleToInt32Bits(f);
		if (b == 0) return "0p0";
		if (b == 1 << 31) return "-0p0";
		var sub = (b & 0x7f800000) == 0;
		return new StrMake() + (b < 0 ? "-" : "") + (sub ? "0." : "1.") +
			(b << 1 & 0xFFffff).ToString("x6") + 'p' + (sbyte)(sub ? -126 : (byte)(b >> 23) - 127);
	}
}

public partial class Synter
{
	protected override void InitDump()
	{
		base.InitDump();
		if (mer != null)
			dumps = mer.Dumps;
	}

	public override string Dumps(object d)
	{
		if (d is Kord k && k != default) return Dumper.Lek(k).ToString();
		if (d is Nord n) return ((Syn)n).ToString();
		return base.Dumps(d);
	}
}
