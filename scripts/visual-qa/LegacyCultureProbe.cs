using System;
using System.Globalization;
public static class LegacyCultureProbe {
    public static int Main(string[] args) {
        Console.OutputEncoding=new System.Text.UTF8Encoding(false);
        foreach(string name in args) {
            if(name.StartsWith("list:")) {
                foreach(var item in CultureInfo.GetCultures(CultureTypes.AllCultures))if(item.Name.StartsWith(name.Substring(5)))Console.WriteLine("AVAILABLE|"+item.Name);
                continue;
            }
            try {
                var culture=new CultureInfo(name);
                Console.WriteLine("PASS|"+name+"|"+culture.Name+"|"+String.Join(",",culture.DateTimeFormat.MonthNames));
            } catch(Exception error) {Console.WriteLine("FAIL|"+name+"|"+error.Message.Replace('\n',' '));}
        }
        return 0;
    }
}
