//
// Qutum 10 Compiler
// Copyright 2008-2027 Qianyan Cai
// Under the terms of the GNU General Public License version 3
// http://qutum.com  http://qutum.cn
//
using qutum.baser;
using qutum.parser;
using qutum.syntax;
using System;
using System.IO;

namespace qutum.compile;

static class Qutumc
{
	static void Main(string[] args)
	{
		using var env = EnvWriter.Use(true);
		try {
			string file;
			if (args.Length > 0)
				file = args[0];
			else {
				env.Write("Qutum file ? "); env.Flush();
				file = Console.ReadLine();
			}
			var bs = File.ReadAllBytes(file);
			using var ser = new Synter().Use(new());
			ser.ler.Use(new LerRead<byte>(new(bs)));
			ser.Parse().Dumper(ser.Dumps);
		}
		catch (Exception e) {
			env.WriteLine(e);
		}
	}
}
