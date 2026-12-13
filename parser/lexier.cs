//
// Qutum 10 Compiler
// Copyright 2008-2027 Qianyan Cai
// Under the terms of the GNU General Public License version 3
// http://qutum.com  http://qutum.cn
//
namespace qutum.parser;

// lexic token
public partial struct Lexi<K> : IJot<Bytex> where K : struct
{
	public K key;
	public BytexJ j; // jot of read: on >=0, jot of error read: on <0
	public int err; // error: <0, no error: >=0
	public object value;

	public readonly Bytex on => j.on;
	public readonly Bytex to => j.to;
	public readonly Bytex via => j.via;
	public readonly bool any => j.any;
	public readonly bool nil => j.nil;
	public readonly Bytex size => j.size;
	public readonly BytexJ jot => j;
}

public class Lexier<K> : Lexier<K, Arr<X<Lexi<K>>, Lexi<K>, X0>> where K : struct
{
	public Lexier(LerUnit<K> begin) : base(begin) { }
}

// each unit is just before next byte or after latest byte of wad
public sealed class LerUnit<K> where K : struct
{
	internal int index;
	internal K key;
	internal Wadx wad; // first is 1
	internal int prez; // count bytes which next[byte] are this unit
	internal LerUnit<K>[] next; // [next unit of byte], byte >= 128: [128]
	internal LerUnit<K> go; // when next==null or next[byte]==null or backward
							// go.next != null, go to begin: eor or error
	internal EX<UnitHow, Bytex> how; // match: -1, mismatch to error: -3, mismatch to backward bytes: >=0
									 // no backward cross wads nor duplicate bytes

	internal LerUnit(ref int index) => this.index = ++index;
}

// lexic parser
// K for lexic key i.e lexeme
public partial class Lexier<K, Ls> : LerArr<Lexi<K>, Ls>
	where K : struct where Ls : IArrAd<X<Lexi<K>>, Lexi<K>, X0>, new()
{
	readonly LerUnit<K> begin;
	protected Lexer<byte> read;
	Buf<Bytex, byte, X0> bs = new(LexGram<K>.Alt.ConBytez); // { latest bytes }
	BytexJ wj; // jot of read for current wad
	protected BytexJ lj; // jot of read for current lexi
	public List1<int, Lexi<K>> errs = []; // { error lexi }: not null, error in lexs: null

	public Lexier(LerUnit<K> begin) => this.begin = begin;

	public virtual IDisposable Begin(Lexer<byte> read)
	{
		Dispose();
		this.read = read;
		return this;
	}

	// results keep available
	public override void Dispose()
	{
		base.Dispose();
		read?.Dispose(); read = null;
		bs.Clear(); wj = default; lj = (Bytex._l, Bytex._l); errs?.Clear();
	}

	public override bool Next()
	{
		if (loc.IncLess(lexs.via)) return true;
		var u = begin;
	Wad: wj.on = wj.via;
		if (lj.on == Bytex._l) lj.on = wj.on;
	Next: if (wj.via >= bs.via)
			if (read.Next())
				bs.Ad(read.Lex());
			else if (u == begin || wj.via > bs.via) {
				if (wj.via != bs.via + 2) { // eor only once
					Eor(bs.via);
					wj.via = bs.via + 2;
				}
				return loc < lexs.via;
			}
			else // eor but lexi not end
				goto Go;
		byte b = bs[wj.via];
		if (u.next[b < 128 ? b : 128] is LerUnit<K> v) { // one byte by one, even for utf
			u = v; wj.via++;
			if (u.next != null)
				goto Next;
		}
	Go: var go = u.go;
		if (u.how.X(out var x)) { // failed to greedy
			wj.via -= x; u = u.go; go = u.go; // backward bytes directly
		}
		bool end;
		if (u.how.Is(UnitHow.match)) { // match a wad 
			end = go == begin;
			Wad(u.key, u.wad, ref end, wj);
			if (end) go = begin;
		}
		else { // error wad
			end = go == begin || wj.via >= bs.via;
			WadErr(u.key, u.wad, end, wj.via < bs.via ? bs[wj.via] : -1, wj);
			wj.via++; // shift a byte
		}
		if (end) lj = (Bytex._l, Bytex._l);
		if (go == begin && loc < lexs.via)
			return true;
		u = go;
		goto Wad;
	}

	protected void BackByte(Bytex via)
	{
		if (via <= bs.on)
			throw new("back too much bytes");
		wj.via = via;
	}

	// make each wad of a lexi
	protected virtual void Wad(K key, Wadx wad, ref bool end, BytexJ j)
	{
		if (end) {
			lj.via = j.via;
			Span<byte> s = lj.size <= 1024 ? stackalloc byte[+lj.size] : new byte[+lj.size];
			read.Lexs(lj, s);
			Lexi(key, lj, Encoding.UTF8.GetString(s));
		}
	}

	// error wad; eor: Byte < 0
	protected virtual void WadErr(K key, Wadx wad, bool end, int Byte, BytexJ j)
	{
		Error(key, j, Byte >= 0 ? (char)Byte : null);
	}

	protected void Lexi(K key, BytexJ j, object value) => Add(new() { key = key, j = j, value = value });
	protected void Error(K key, BytexJ j, object value)
	{
		var l = new Lexi<K> { key = key, j = j, value = value, err = -1 };
		if (errs != null) errs.Ad(l); else Add(l);
	}

	// exclusive loc via end of read
	protected virtual void Eor(Bytex via) { }
}
