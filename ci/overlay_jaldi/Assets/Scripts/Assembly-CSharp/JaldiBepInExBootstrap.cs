using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using UnityEngine;

// Loads the bundled BepInEx + UnityExplorer tree from Resources into
// Application.persistentDataPath/BepInEx and starts BepInEx in-process on
// Mono. User-added plugins in that persistent BepInEx/plugins folder are
// discovered by the normal Chainloader scan.
public static class JaldiBepInExBootstrap
{
	private const string Magic = "JBE1";
	private static bool ran;
	private static string root;
	private static readonly object resolveLock = new object();

	public static bool Initialized { get; private set; }
	public static bool Failed { get; private set; }
	public static string RootPath { get { return root; } }

	public static void Init()
	{
		if (ran) return;
		ran = true;
		try
		{
			string persistent = Application.persistentDataPath;
			root = Path.Combine(persistent, "BepInEx");
			Directory.CreateDirectory(root);
			Log("portable BepInEx boot root=" + root);

			ExtractBundledTree(root);
			Log("extracted bundled BepInEx files");

			AppDomain.CurrentDomain.AssemblyResolve += OnAssemblyResolve;

			string core = Path.Combine(root, "core");
			string plugins = Path.Combine(root, "plugins");
			Directory.CreateDirectory(plugins);
			Directory.CreateDirectory(Path.Combine(root, "config"));

			string[] critical =
			{
				"Mono.Cecil.dll",
				"Mono.Cecil.Mdb.dll",
				"Mono.Cecil.Pdb.dll",
				"Mono.Cecil.Rocks.dll",
				"MonoMod.Utils.dll",
				"MonoMod.RuntimeDetour.dll",
				"0Harmony.dll"
			};
			for (int i = 0; i < critical.Length; i++)
			{
				string p = Path.Combine(core, critical[i]);
				if (File.Exists(p))
				{
					try { Assembly.LoadFrom(p); }
					catch (Exception e) { Log("preload " + critical[i] + ": " + e.Message); }
				}
			}

			string bepPath = Path.Combine(core, "BepInEx.dll");
			if (!File.Exists(bepPath))
			{
				throw new FileNotFoundException("BepInEx.dll missing after extraction", bepPath);
			}
			Assembly bep = Assembly.LoadFrom(bepPath);
			Log("loaded BepInEx.dll " + bep.GetName().Version);

			Type pathsType = bep.GetType("BepInEx.Paths", true);
			MethodInfo setPaths = pathsType.GetMethod("SetExecutablePath",
				BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
				null,
				new[] { typeof(string), typeof(string), typeof(string), typeof(string[]) },
				null);
			if (setPaths == null)
			{
				throw new MissingMethodException("BepInEx.Paths.SetExecutablePath not found");
			}
			string exePath = Path.Combine(root, "JALDI.exe");
			string managedPath = Path.Combine(root, "managed");
			Directory.CreateDirectory(managedPath);
			string[] search = new[] { core, plugins };
			setPaths.Invoke(null, new object[] { exePath, root, managedPath, search });
			Log("Paths configured; managed=" + managedPath);

			Type chainType = bep.GetType("BepInEx.Bootstrap.Chainloader", true);
			MethodInfo init = null;
			MethodInfo[] methods = chainType.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			for (int i = 0; i < methods.Length; i++)
			{
				if (methods[i].Name == "Initialize" && methods[i].GetParameters().Length == 3)
				{
					init = methods[i];
					break;
				}
			}
			if (init == null)
			{
				throw new MissingMethodException("BepInEx Chainloader.Initialize not found");
			}
			string universePath = Path.Combine(Path.Combine(plugins, "sinai-dev-UnityExplorer"), "UniverseLib.Mono.dll");
			if (File.Exists(universePath))
			{
				try { Assembly.LoadFrom(universePath); }
				catch (Exception e) { Log("preload UniverseLib: " + e.Message); }
			}
			JaldiUnityBundleFix.Install();
			init.Invoke(null, new object[] { null, false, null });

			MethodInfo start = chainType.GetMethod("Start",
				BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
				null, Type.EmptyTypes, null);
			if (start == null)
			{
				throw new MissingMethodException("BepInEx Chainloader.Start not found");
			}
			start.Invoke(null, null);
			Initialized = true;
			Log("Chainloader.Start completed");
		}
		catch (Exception e)
		{
			Failed = true;
			Exception inner = e is TargetInvocationException && e.InnerException != null ? e.InnerException : e;
			Log("FATAL: " + inner.ToString());
			Debug.LogError("[Jaldi-BepInEx] " + inner);
		}
		TryDirectExplorer();
	}

	private static Type FindLoadedType(string fullName)
	{
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		for (int i = 0; i < assemblies.Length; i++)
		{
			try
			{
				Type t = assemblies[i].GetType(fullName, false);
				if (t != null) return t;
			}
			catch { }
		}
		return null;
	}

	private static void TryDirectExplorer()
	{
		try
		{
			if (string.IsNullOrEmpty(root)) return;
			Type pluginType = FindLoadedType("UnityExplorer.ExplorerBepInPlugin");
			if (pluginType == null)
			{
				string pluginDir = Path.Combine(Path.Combine(root, "plugins"), "sinai-dev-UnityExplorer");
				string universePath = Path.Combine(pluginDir, "UniverseLib.Mono.dll");
				if (File.Exists(universePath))
				{
					try { Assembly.LoadFrom(universePath); Log("direct explorer: loaded UniverseLib"); }
					catch (Exception e) { Log("direct explorer: UniverseLib load failed: " + e.Message); }
				}
				string explorerPath = Path.Combine(pluginDir, "UnityExplorer.BIE5.Mono.dll");
				if (!File.Exists(explorerPath))
				{
					Log("direct explorer: dll missing at " + explorerPath);
					return;
				}
				Assembly asm = Assembly.LoadFrom(explorerPath);
				Log("direct explorer: loaded " + asm.FullName);
				pluginType = asm.GetType("UnityExplorer.ExplorerBepInPlugin", false);
			}
			if (pluginType == null)
			{
				Log("direct explorer: ExplorerBepInPlugin type missing");
				return;
			}
			UnityEngine.Object existing = UnityEngine.Object.FindObjectOfType(pluginType);
			if (existing == null)
			{
				GameObject go = new GameObject("JaldiUnityExplorer");
				UnityEngine.Object.DontDestroyOnLoad(go);
				go.AddComponent(pluginType);
				Log("direct explorer: added ExplorerBepInPlugin component");
			}
			else
			{
				Log("direct explorer: plugin component already exists");
			}
		}
		catch (Exception e)
		{
			Exception inner = e is TargetInvocationException && e.InnerException != null ? e.InnerException : e;
			Log("direct explorer FAILED: " + inner.ToString());
		}
	}

	private static void ExtractBundledTree(string rootDir)
	{
		TextAsset asset = Resources.Load<TextAsset>("JaldiBepInEx");
		if (asset == null)
		{
			throw new Exception("Resources/JaldiBepInEx.bytes missing");
		}
		using (MemoryStream ms = new MemoryStream(asset.bytes))
		using (BinaryReader br = new BinaryReader(ms))
		{
			string magic = Encoding.ASCII.GetString(br.ReadBytes(4));
			if (magic != Magic)
			{
				throw new Exception("Bad JaldiBepInEx archive magic: " + magic);
			}
			int count = br.ReadInt32();
			for (int i = 0; i < count; i++)
			{
				int pathLen = br.ReadInt32();
				string rel = Encoding.UTF8.GetString(br.ReadBytes(pathLen)).Replace('\\', '/').TrimStart('/');
				long dataLen = br.ReadInt64();
				byte[] data = br.ReadBytes((int)dataLen);
				if (data.Length != (int)dataLen)
				{
					throw new EndOfStreamException("Truncated archive at " + rel);
				}
				if (rel.Length == 0 || rel.Contains(".."))
				{
					continue;
				}
				string dst = Path.Combine(rootDir, rel.Replace('/', Path.DirectorySeparatorChar));
				string parent = Path.GetDirectoryName(dst);
				if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);

				bool coreFile = rel.StartsWith("core/");
				bool bundledPlugin = rel.StartsWith("plugins/sinai-dev-UnityExplorer/");
				bool configFile = rel.StartsWith("config/");
				if (File.Exists(dst) && !coreFile && !bundledPlugin)
				{
					// Preserve user configs and any user plugins.
					if (configFile || rel.StartsWith("plugins/")) continue;
				}
				File.WriteAllBytes(dst, data);
			}
		}
	}

	private static Assembly OnAssemblyResolve(object sender, ResolveEventArgs args)
	{
		try
		{
			AssemblyName requested = new AssemblyName(args.Name);
			string simpleName = requested.Name;
			if (string.IsNullOrEmpty(simpleName)) return null;

			Assembly[] loaded = AppDomain.CurrentDomain.GetAssemblies();
			for (int i = 0; i < loaded.Length; i++)
			{
				if (string.Equals(loaded[i].GetName().Name, simpleName, StringComparison.OrdinalIgnoreCase))
				{
					return loaded[i];
				}
			}

			lock (resolveLock)
			{
				loaded = AppDomain.CurrentDomain.GetAssemblies();
				for (int i = 0; i < loaded.Length; i++)
				{
					if (string.Equals(loaded[i].GetName().Name, simpleName, StringComparison.OrdinalIgnoreCase))
					{
						return loaded[i];
					}
				}
				if (string.IsNullOrEmpty(root)) return null;
				string[] dirs =
				{
					Path.Combine(root, "core"),
					Path.Combine(root, "plugins"),
					Path.Combine(root, "patchers")
				};
				string wanted = simpleName + ".dll";
				for (int d = 0; d < dirs.Length; d++)
				{
					if (!Directory.Exists(dirs[d])) continue;
					string[] files = Directory.GetFiles(dirs[d], "*.dll", SearchOption.AllDirectories);
					for (int f = 0; f < files.Length; f++)
					{
						if (string.Equals(Path.GetFileName(files[f]), wanted, StringComparison.OrdinalIgnoreCase))
						{
							try
							{
								Assembly a = Assembly.LoadFrom(files[f]);
								Log("resolved " + simpleName + " -> " + files[f]);
								return a;
							}
							catch (Exception e)
							{
								Log("resolve load failed " + files[f] + ": " + e.Message);
							}
						}
					}
				}
			}
		}
		catch (Exception e)
		{
			Log("resolver error: " + e.Message);
		}
		return null;
	}

	public static void Log(string message)
	{
		try
		{
			string path = Path.Combine(Application.persistentDataPath, "JaldiBepInEx.log");
			File.AppendAllText(path, "[" + DateTime.Now.ToString("HH:mm:ss.fff") + "] " + message + "\n");
		}
		catch
		{
		}
	}
}
