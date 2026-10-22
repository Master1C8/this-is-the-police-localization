using System;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;
using System.Xml.Serialization;

// Executes only the real settings-publication method in the game's legacy Mono.
// Uninitialized fixtures avoid GameSettings constructors/Unity APIs. No profiles,
// disk settings, saves, native game executable or scenes are opened.
public static class LaunchLanguageProbe {
    public static int Main(string[] args) {
        string directory = Path.GetFullPath(args[0]); int expected = int.Parse(args[1]);
        Assembly unity = Assembly.LoadFrom(Path.Combine(directory, "UnityEngine.dll"));
        Assembly game = Assembly.LoadFrom(Path.Combine(directory, "Assembly-CSharp.dll"));
        Type type = game.GetType("GameSettings", true), language = unity.GetType("UnityEngine.SystemLanguage", true);
        BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        FieldInfo field = type.GetField("language", all);
        MethodInfo publish = type.GetMethod("set_Current", all), current = type.GetMethod("get_Current", all);
        object settings = FormatterServices.GetUninitializedObject(type);
        field.SetValue(settings, Enum.ToObject(language, 10)); // Existing English settings.
        publish.Invoke(null, new object[] { settings });
        if (Convert.ToInt32(field.GetValue(settings)) != expected || current.Invoke(null, null) != settings)
            throw new Exception("Native settings did not receive selected locale");
        object selected = field.GetValue(settings);
        XmlSerializer serializer = new XmlSerializer(language);
        StringWriter writer = new StringWriter(); serializer.Serialize(writer, selected);
        object restored = serializer.Deserialize(new StringReader(writer.ToString()));
        if (Convert.ToInt32(restored) != expected) throw new Exception("Enum persistence failed");
        // Publishing null preserves the native clear-current behavior.
        publish.Invoke(null, new object[] { null });
        if (current.Invoke(null, null) != null) throw new Exception("Null current behavior changed");
        int shaped = 0;
        if (args.Length > 2) {
            Assembly fonts = Assembly.LoadFrom(Path.Combine(directory, "VnrFontRuntime.dll"));
            Type shaper = fonts.GetType("VNRevival.TextShaper", false);
            if (shaper != null) {
                MethodInfo shape = shaper.GetMethod("Shape", all), missing = shaper.GetMethod("GetUnmappedSpans", all);
                foreach (string line in File.ReadAllLines(args[2])) {
                    string value = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(line));
                    shape.Invoke(null, new object[] { value }); shaped++;
                }
                string[] unknown = (string[])missing.Invoke(null, null);
                if (unknown.Length != 0) throw new Exception("Unprepared script spans: " + unknown.Length);
            }
        }
        Console.WriteLine("PASS|" + expected + "|" + selected + "|existing-English-overridden|enum-roundtrip|null-preserved|shaped=" + shaped);
        return 0;
    }
}
