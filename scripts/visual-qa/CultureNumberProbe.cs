using System;
using System.Globalization;
public static class LegacyCultureProbe {
 public static int Main(string[] args) {
  Console.OutputEncoding=new System.Text.UTF8Encoding(false);
  foreach(string name in args) {
   try { var c=new CultureInfo(name); var n=c.NumberFormat;
    Console.WriteLine(name+"|N2="+(1234567.89).ToString("N2",c)+"|negative="+(-12345).ToString("N0",c)+"|decimal="+n.NumberDecimalSeparator+"|group="+n.NumberGroupSeparator+"|negativePattern="+n.NumberNegativePattern+"|percent="+(.125).ToString("P1",c));
   } catch(Exception e) {Console.WriteLine(name+"|ERROR="+e.Message.Replace('\n',' '));}
  } return 0;
 }
}
