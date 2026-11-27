//
// Qutum 10 Compiler
// Copyright 2008-2027 Qianyan Cai
// Under the terms of the GNU General Public License version 3
// http://qutum.com  http://qutum.cn
//
// alt indices
global using AltXs = qutum.parser.BitSet<qutum.parser.XAlt>;
// SynForm index
global using Formx = qutum.parser.X<qutum.parser.SynForm>;
// key ordinal indices
global using KordXs = qutum.parser.BitSet<char>;
// recovery key ordinal index
global using Krecx = qutum.parser.X<sbyte>;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace qutum.parser;

// key ordinal type
using Kord = char;
// name ordinal type
using Nord = ushort;
// stack index
using Stax = X<SynStack<char>>;

// syntax tree
public partial class Synt<N, T, L> : Tree<T> where T : Synt<N, T, L>
{
	public N name;
	public Jot<X<L>> j; // jot of lexs: on >=0, jot of error lexs: on <0
	public sbyte err; // no error: 0, recovered: 1, error: -1, cyclic: -2, lex error: -3
	public object info; // lexi, error info, error synt of recovery ...
}

public class SyntStr : Synt<string, SyntStr, char>
{
}

public sealed partial class SynAlt<N>
{
	public N name;
	public Conx size;
	public Conx lex; // save main lex at this index to synt.info, no save: <0
	public Krecx rec; // recovery key ordinal index, no: <0
	public sbyte synt; // make synt: as synter: 0, omit: -1, make: 1, lift left: 2, lift right: 3
	public N syntName;
	public string label;
}
public sealed partial class SynForm
{
	public Formx index;
	public OrdFormx<Kord> goKs; // for each key: shift to: form index, reduce: -2-alt index, error: -1
	public OrdFormx<Nord> goNs; // for each name: form index, error: -1
	public Formx other = Formx.No; // reduce by other key ordinals
	public string err; // error info
	public Arr<int, (Altx alt, Conx want), X0> recs = []; // { recovery alt index and want ... }

	public static Formx Redu(Altx alt) => (Formx)(-2 - +alt);
	public static Altx Redu(Formx form) => (Altx)(-2 - +form);
}
public partial struct OrdFormx<Ord> where Ord : struct, IBinaryInteger<Ord>
{
	public Formx[] F; // at ordinal or compact index
	public Ord[] O; // compact: { ordinals ... }, normal: null

	public readonly Formx this[Ord o] {
		get => O == null ? int.CreateTruncating(o) is var y && y < F.Length ? F[y] : Formx.No
			: O.Length switch {
				1 => O[0] == o ? F[0] : Formx.No,
				2 => O[0] == o ? F[0] : O[1] == o ? F[1] : Formx.No,
				3 => O[0] == o ? F[0] : O[1] == o ? F[1] : O[2] == o ? F[2] : Formx.No,
				4 => O[0] == o ? F[0] : O[1] == o ? F[1] : O[2] == o ? F[2] : O[3] == o ? F[3] : Formx.No,
				_ => Array.BinarySearch(O, o) is var z and >= 0 ? F[z] : Formx.No
			};
	}
}
internal class SynStack<L> : List1<Stax,
	// (form, lex loc i.e synt start, synt or null for lex)
	(SynForm form, X<L> loc, object what)>
{
	internal Func<Altx, Krecx> altRec;
	Arr<Krecx, Arr<int, Stax, X0>, X0> recSs; // { each recovery key: { 0, recovery stack index... } }

	public (SynForm form, X<L> loc, object what) Tail(Conx x) => Tail((Stax)(+x));

	internal void Push(SynForm form, X<L> loc, object what)
	{
		Ad((form, loc, what));
		if (recSs.any)
			foreach (var a in form.recs)
				recSs[altRec(a.alt)].Ad(to);
	}
	internal void Pops(Stax? on = null, Conx? tail = null)
	{
		var o = on ?? (via - (Stax)(+tail ?? 1));
		Drop((o, via));
		if (recSs.any)
			foreach (var (ss, x) in recSs.Each()) {
				var y = ss.to; for (; o <= ss[y]; y--) ;
				recSs[x].Drop((y + 1, ss.via));
			}
	}
	internal Arr<Krecx, Arr<int, Stax, X0>, X0> RecStax(Krecx krecSize)
	{
		if (recSs.any || krecSize.zero) return recSs;
		recSs = new(krecSize);
		foreach (var (_, x) in recSs.Each())
			recSs[x] = new(+size + 1, (0, 1));
		foreach (var ((f, _, _), x) in Each())
			foreach (var a in f?.recs ?? [])
				recSs[altRec(a.alt)].Ad(x);
		return recSs;
	}
	public override SynStack<L> Clear() { base.Clear(); recSs = default; return this; }
}

// syntax parser
public class Synter<K, N, T, Ler> : Synter<K, Lexi<K>, N, T, Ler>
	where K : struct where T : Synt<N, T, Lexi<K>>, new() where Ler : class, Lexer<K, Lexi<K>>
{
	public Synter(Func<Ler, Kord> keyOrd, Func<N, Nord> nameOrd, SynterNew<N> New)
		: base(keyOrd, nameOrd, New) { }
}

public class SynterStr : Synter<char, char, string, SyntStr, LerStr>
{
	public SynterStr(Func<string, Nord> nameOrd, SynterNew<string> New)
		: base(ler => ler.Lex(), nameOrd, New) { }
}

public record struct SynterNew<N>
	(Arr<Altx, SynAlt<N>, X0> alts, Arr<Formx, SynForm, X0> forms, Arr<Krecx, Kord, X0>? recKs = null);

// syntax parser using LR algorithm
// K for lexical key i.e lexeme, L for lexical token
// N for syntax name i.e synteme, T for syntax tree
public partial class Synter<K, L, N, T, Ler>
	where K : struct where T : Synt<N, T, L>, new() where Ler : class, Lexer<K, L>
{
	readonly Arr<Altx, SynAlt<N>, X0> alts; // reduce [0] by eor: accept
	readonly Arr<Formx, SynForm, X0> forms;
	readonly SynForm init;
	readonly Arr<Krecx, Kord, X0>? recKs; // { recovery key ordinal ... }

	protected Func<Ler, Kord> keyOrd; // ordinal from 1, default for eor: 0
	protected Func<N, Nord> nameOrd; // ordinal from 1

	public Ler ler;
	public bool recover = false; // whether recover errors
	public bool synt = true; // make synt tree by default, always make recovery synt

	public Synter(Func<Ler, Kord> keyOrd, Func<N, Nord> nameOrd, SynterNew<N> New)
	{
		this.keyOrd = keyOrd; this.nameOrd = nameOrd;
		alts = New.alts; forms = New.forms; recKs = New.recKs;
		if (+alts.size is 0 or > 32767)
			throw new($"{nameof(alts)} size {alts.size}");
		if (+forms.size is 0 or > 32767)
			throw new($"{nameof(forms)} size {forms.size}");
		stack = new() { altRec = a => alts[a].rec };
		init = forms[Formx.Z] ?? forms[Formx.l];
		foreach (var (f, fx) in forms.Each())
			f?.index = fx;
		InitDump();
	}

	public virtual Synter<K, L, N, T, Ler> Begin(Ler ler) { this.ler = ler; return this; }

	SynStack<L> stack;

	// accept or reject, no synt no error info no recovery
	public virtual bool Check()
	{
		stack.Clear();
		stack.Push(init, X<L>.No, null);
	Read:
		(Stax min, int loop) stuck = (stack.to, 0);
		var key = ler.Next() ? keyOrd(ler) : default;
	Loop:
		var form = stack.tail.form;
		var go = form.goKs[key];
		if (go > Formx.No) { // shift
			stack.Push(forms[go], X<L>.No, null);
			goto Read;
		}
		else if (go < Formx.No) { // reduce
			var alt = alts[SynForm.Redu(go)];
			stack.Pops(tail: alt.size);
			form = stack.tail.form;
			go = form.goNs[nameOrd(alt.name)];
			if (go > Formx.No) {
				stack.Push(forms[go], X<L>.No, null);
				if (stack.to < stuck.min) (stuck.min, stuck.loop) = (stack.to, 1);
				else if (++stuck.loop >= 100) goto Reject; // stack stuck without shift
				goto Loop;
			}
			else if (key == default) {
				stack.Clear();
				return true; // reduce alts[0] by eor, accept
			} // reduce alts[0] by others, reject
		} // error
	Reject:
		stack.Clear();
		return false;
	}

	// make synt tree followed by errors
	public virtual T Parse()
	{
		var errs = new T { err = -1, info = 0 };
		stack.Clear();
		stack.Push(init, ler.Loc(), null);
	Read:
		(Stax min, int loop) stuck = (stack.to, 0);
		var key = ler.Next() ? keyOrd(ler) : default;
	Loop:
		var form = stack.tail.form;
		var go = form.goKs[key];
		if (go > Formx.No) { // shift
			stack.Push(forms[go], ler.Loc(), null);
			goto Read;
		}
		(sbyte err, Conx size, T info) redu = default;
	Reduce:
		T synt;
		if (go < Formx.No) { // reduce
			(var name, var loc, synt) = Reduce(go, ref redu);
			form = stack.tail.form;
			go = form.goNs[name];
			if (go > Formx.No) {
				stack.Push(forms[go], loc, synt);
				if (stack.to < stuck.min) (stuck.min, stuck.loop) = (stack.to, 1);
				else if (++stuck.loop >= 100) goto Cyclic; // stack stuck without shift
				goto Loop;
			}
			else if (key == default) {
				stack.Clear();
				return (synt ?? new()).Append(errs.head?.up); // reduce alts[0] by eor, accept
			} // reduce alts[0] by others, error
		}
		// error: other, recover, accept, reject
		redu = Error(form, ref key, ref go, errs);
		if (redu.err >= 0)
			goto Reduce;
		stack.Clear();
		return errs; // reject
	Cyclic:
		stack.Clear();
		(synt ??= new()).err = -2;
		synt.info = "maybe infinite loop due to cyclic grammar or recovery";
		return errs.Add(synt);
	}

	(Nord name, X<L> loc, T synt) Reduce(Formx go, ref (sbyte err, Conx size, T info) redu)
	{
		var alt = alts[SynForm.Redu(go)];
		if (redu.err == 0)
			redu.size = alt.size;
		var loc = redu.size.pos ? stack.Tail(redu.size).loc : stack.tail.loc + 1;
		if (redu.err > 0 && redu.info is T e && loc > e.j.on)
			loc = e.j.on; // recovery synt start
		bool make = alt.synt > 0 || alt.synt == 0 && this.synt;
		T synt = make || redu.err > 0 ? new() { // for omitted recovery synt, append it
			name = alt.syntName, j = (loc, ler.Loc()), dump = dump >= 3 ? alt : alt.label,
			err = redu.err, info = redu.info,
		} : null;
		for (var x = redu.size - 1; x.zpos; x--) { // backward
			var (_, l, what) = stack.Tail(redu.size - x);
			if (what is T t)
				if (!make // flatten synts
					|| alt.synt == 2 && x.zero) // lift first synt as prev
					synt = t.Append(synt); // maybe slow if deep left recursive
				else if (alt.synt == 3 && x == redu.size - 1) // lift last synt as next
					synt.Append(t);
				else
					synt.HeadAdd(t);
			else if (make && x == alt.lex)
				synt.info ??= ler.Lex(l);
		}
		stack.Pops(tail: redu.size);
		return (nameOrd(alt.name), loc, synt);
	}

	(sbyte err, Conx size, T info) Error(SynForm form, ref Kord key, ref Formx go, T errs)
	{
		(Stax sx, Altx a, Conx want) rec = (Stax.Z, Altx.No, Conx.No);
		if (go.no && form.other.yes) // reduce by other key ordinals
			if (!recover || stack.tail.form.recs.nil) {
				go = form.other;
				return (0, Conx.No, null);
			}
		T e = new() {
			j = (ler.Loc(), ler.Loc() + (key != default ? 1 : 0)), err = -1,
			info = (int)errs.info == 100 ? "more than 100 errors ..."
				: form.err ?? (go < Formx.No ? SerMaker<K, N>.ErrEor : "unknown error"),
		};
		if ((int)errs.info <= 100)
			errs.Add(e).info = (int)errs.info + 1;
		// recovery disabled
		if (!recover)
			return (-1, Conx.No, null);
		// want a recovery key right now, fake it
		if (key != default) {
			rec = Fake(key, Krecx.No, stack.to);
			if (rec.sx.pos) {
				go = SynForm.Redu(rec.a);
				e.j.via = e.j.on;
				return (1, rec.want, e); // recover
			}
		}
		// recovery stack
		var recSs = stack.RecStax(recKs?.size ?? Krecx.Z);
		// read until one recovery key and shift it
		for (; rec.sx.zero; key = ler.Next() ? keyOrd(ler) : default)
			// not found, fake it
			if (key == default) {
				var sx = Stax.l;
				foreach (var (ss, x) in recSs.Each())
					if (ss.tail >= sx && Fake(key, x, ss.tail) is var r && r.sx.pos)
						if (r.sx > sx || r.want > rec.want)
							sx = (rec = r).sx; // latest recovery stack and most want
				if (rec.sx.zero)
					return (-1, Conx.No, null); // can not recover, reject
			}
			else if (recKs?.BinFind(key) is Krecx kx && kx.yes && recSs[kx].tail is var sx && sx.pos)
				foreach (var (a, want) in stack[sx].form.recs)
					if (alts[(rec = (sx, a, want)).a].rec == kx) // latest alt due to reversed index
						break;
		// recover
		stack.Pops(rec.sx + 1);
		go = SynForm.Redu(rec.a);
		e.name = alts[rec.a].name;
		return (1, rec.want, e);
	}

	(Stax sx, Altx a, Conx want) Fake(Kord key, Krecx kx, Stax sx)
	{
		if (key != default)
			foreach (var (a, want) in stack[sx].form.recs)
				if (alts[a].lex.yes && want.pos && want == alts[a].size - 1) // final key
					return (sx, a, want);
		if (key == default)
			foreach (var (a, want) in stack[sx].form.recs)
				if ((kx.no || alts[a].rec == kx) && (want.pos || sx < stack.to))
					return (sx, a, want);
		return (Stax.Z, Altx.No, Conx.No);
	}
}

public partial struct OrdFormx<Ord>
{
	public readonly IEnumerable<(Formx fx, Ord ord)> Full()
	{
		for (var x = 0; x < F.Length; x++)
			yield return (F[x], O?[x] ?? Ord.CreateTruncating(x));
	}
	public readonly IEnumerable<(Formx fx, Ord ord)> Yes()
	{
		foreach (var o in Full()) if (o.fx.yes) yield return o;
	}

	public static OrdFormx<Ord> Compact<X>(Arr<X, Formx, X0> fs, Arr<X, Ord, X0> os, int compact = 50)
		where X : IUnaryPlusOperators<X, int>, IAdditionOperators<X, int, X>
	{ // TODO better compact
		OrdFormx<Ord> S = new();
		int z = int.CreateTruncating(os.tail), zz;
		if (z < compact || (zz = fs.Count(x => x.yes)) >= z >>> 3) {
			S.F = new Formx[z + 1];
			Array.Fill(S.F, Formx.No);
			foreach (var (f, i) in fs.Each())
				S.F[int.CreateTruncating(os[i])] = f;
		}
		else {
			(S.F, S.O) = (new Formx[zz], new Ord[zz]);
			int I = 0;
			foreach (var (o, i) in os.Each())
				if (fs[i].yes)
					(S.F[I], S.O[I++]) = (fs[i], o);
		}
		return S;
	}
}
