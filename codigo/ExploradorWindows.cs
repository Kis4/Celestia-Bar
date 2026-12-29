// O que o explorador novo pede ao Windows: o menu completo do botao direito, a Lixeira, a rede, os recentes, os tipos de "Novo", compactar e o desfazer.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;

namespace BarraLateral
{
    // ---------- Pastas que nao sao pastas de verdade ----------
    public static class Casca
    {
        public const string LIXO = "::lixeira", RECENTES = "::recentes", REDE = "::rede";
        public static bool Especial(string p) { return p != null && (p.StartsWith("::") || Computador(p)); }
        // "\\nome", sem uma pasta compartilhada depois
        public static bool Computador(string p) { return p != null && p.StartsWith("\\\\") && p.TrimEnd('\\').IndexOf('\\', 2) < 0; }
        public static string Nome(string p) { return p == LIXO ? "Lixeira" : p == RECENTES ? "Recentes" : p == REDE ? "Rede" : null; }
        static object Meta(object o, string n, BindingFlags f, params object[] a) { return o.GetType().InvokeMember(n, f, null, o, a); }
        static object Ler(object o, string n) { return Meta(o, n, BindingFlags.GetProperty); }
        static object Chamar(object o, string n, params object[] a) { return Meta(o, n, BindingFlags.InvokeMethod, a); }
        static void Solta(object o) { if (o != null && Marshal.IsComObject(o)) Marshal.ReleaseComObject(o); }
        // O Windows so conversa sobre estas pastas num fio STA
        public static void Fio(Action a) { Thread t = new Thread(delegate() { try { a(); } catch (Exception e) { while (e.InnerException != null) e = e.InnerException; Registro.Erro("pasta do Windows", e); } }); t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start(); }
        static void Cada(object onde, Func<object, bool> faz)
        {
            object sh = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")), p = null, l = null; try { p = Chamar(sh, "NameSpace", onde); if (p == null) return; l = Chamar(p, "Items"); int n = (int)Ler(l, "Count"); for (int i = 0; i < n; i++) { object x = null; try { x = Chamar(l, "Item", i); if (x != null && !faz(x)) return; } finally { Solta(x); } } } finally { Solta(l); Solta(p); Solta(sh); }
        }
        static DateTime Data(object x, string prop) { try { object v = Chamar(x, "ExtendedProperty", prop); return v is DateTime ? DateTime.SpecifyKind((DateTime)v, DateTimeKind.Utc).ToLocalTime() : DateTime.MinValue; } catch (Exception) { return DateTime.MinValue; } }
        static string Texto(object x, string prop) { try { return Chamar(x, "ExtendedProperty", prop) as string; } catch (Exception) { return null; } }

        // Chamar de um fio STA
        public static List<ItemArq> Listar(string p)
        {
            List<ItemArq> l = new List<ItemArq>(); if (p == RECENTES) return Recentes(); object onde = p == LIXO ? 10 : p == REDE ? 18 : (object)p;
            Cada(onde, delegate(object x)
            {
                ItemArq i = new ItemArq(); i.Nome = Ler(x, "Name") as string ?? "?"; i.Caminho = Ler(x, "Path") as string; i.Pasta = (bool)Ler(x, "IsFolder"); i.Ext = ""; if (i.Caminho == null) return true;
                if (p == LIXO) { string de = Texto(x, "System.Recycle.DeletedFrom"), arq = Path.GetFileName(i.Caminho); i.Pasta = Directory.Exists(i.Caminho); i.Ext = i.Pasta ? "" : Path.GetExtension(i.Caminho).ToLowerInvariant(); if (i.Ext != "" && !i.Nome.EndsWith(i.Ext, StringComparison.OrdinalIgnoreCase)) i.Nome += Path.GetExtension(arq); i.Origem = de; i.Data = Data(x, "System.Recycle.DateDeleted"); if (!i.Pasta) try { i.Tam = new FileInfo(i.Caminho).Length; } catch (Exception) { } }
                else if (!i.Caminho.StartsWith("\\\\")) i.Fora = true; l.Add(i); return true;
            }); return l;
        }
        // Celulares, cameras e outros aparelhos que aparecem em Este computador sem ter uma letra
        public static List<ItemArq> Aparelhos() { List<ItemArq> l = new List<ItemArq>(); Cada(17, delegate(object x) { string p = Ler(x, "Path") as string; if (p != null && !(bool)Ler(x, "IsFileSystem") && p.StartsWith("::")) l.Add(new ItemArq { Nome = Ler(x, "Name") as string, Caminho = p, Ext = "", Pasta = true, Fora = true }); return true; }); return l; }
        static List<ItemArq> Recentes()
        {
            List<ItemArq> l = new List<ItemArq>(); DirectoryInfo d = new DirectoryInfo(Environment.GetFolderPath(Environment.SpecialFolder.Recent)); FileInfo[] f = d.GetFiles("*.lnk"); Array.Sort(f, delegate(FileInfo a, FileInfo b) { return b.LastWriteTime.CompareTo(a.LastWriteTime); }); HashSet<string> ja = new HashSet<string>(StringComparer.OrdinalIgnoreCase); object ws = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            try
            {
                foreach (FileInfo x in f)
                {
                    if (l.Count >= 120) break; object at = null; try { at = Chamar(ws, "CreateShortcut", x.FullName); string p = Ler(at, "TargetPath") as string; if (string.IsNullOrEmpty(p) || p.StartsWith("\\\\") || !ja.Add(p)) continue; bool pasta = Directory.Exists(p); if (!pasta && !File.Exists(p)) continue; l.Add(new ItemArq { Nome = Path.GetFileName(p.TrimEnd('\\')) == "" ? p : Path.GetFileName(p.TrimEnd('\\')), Caminho = p, Pasta = pasta, Ext = pasta ? "" : Path.GetExtension(p).ToLowerInvariant(), Data = x.LastWriteTime, Tam = pasta ? 0 : new FileInfo(p).Length, Origem = Path.GetDirectoryName(p) }); } catch (Exception) { } finally { Solta(at); }
                }
            }
            finally { Solta(ws); } return l;
        }
        public static void Atalho(string arq, string alvo) { object ws = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")), at = null; try { at = Chamar(ws, "CreateShortcut", arq); Meta(at, "TargetPath", BindingFlags.SetProperty, alvo); Meta(at, "WorkingDirectory", BindingFlags.SetProperty, Directory.Exists(alvo) ? alvo : Path.GetDirectoryName(alvo)); Chamar(at, "Save"); } finally { Solta(at); Solta(ws); } }

        // Devolve da Lixeira. "quais" sao os caminhos dentro dela; ou os de antes, quando "deOnde" e verdadeiro
        public static int Restaurar(ICollection<string> quais, bool deOnde)
        {
            Dictionary<string, KeyValuePair<DateTime, string>> alvo = new Dictionary<string, KeyValuePair<DateTime, string>>(StringComparer.OrdinalIgnoreCase); HashSet<string> q = new HashSet<string>(quais, StringComparer.OrdinalIgnoreCase); int n = 0;
            if (deOnde) { Cada(10, delegate(object x) { string p = Path.Combine(Texto(x, "System.Recycle.DeletedFrom") ?? "", NomeInteiro(x)); if (!q.Contains(p)) return true; DateTime d = Data(x, "System.Recycle.DateDeleted"); KeyValuePair<DateTime, string> v; if (!alvo.TryGetValue(p, out v) || d >= v.Key) alvo[p] = new KeyValuePair<DateTime, string>(d, Ler(x, "Path") as string); return true; }); q.Clear(); foreach (KeyValuePair<DateTime, string> v in alvo.Values) q.Add(v.Value); }
            List<object> achados = new List<object>(); object sh = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")), pa = null, l = null;
            try { pa = Chamar(sh, "NameSpace", 10); l = Chamar(pa, "Items"); int t = (int)Ler(l, "Count"); for (int i = 0; i < t; i++) { object x = Chamar(l, "Item", i); if (x != null && q.Contains(Ler(x, "Path") as string)) achados.Add(x); else Solta(x); } foreach (object x in achados) { Chamar(x, "InvokeVerb", "undelete"); n++; Solta(x); } DispatcherFrame f = new DispatcherFrame(); DispatcherTimer r = new DispatcherTimer(); r.Interval = TimeSpan.FromMilliseconds(400); r.Tick += delegate { r.Stop(); f.Continue = false; }; r.Start(); Dispatcher.PushFrame(f); } finally { Solta(l); Solta(pa); Solta(sh); } return n;
        }
        static string NomeInteiro(object x) { string n = Ler(x, "Name") as string ?? "", e = Path.GetExtension(Ler(x, "Path") as string ?? ""); return e != "" && !n.EndsWith(e, StringComparison.OrdinalIgnoreCase) ? n + e : n; }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHEmptyRecycleBin(IntPtr h, string raiz, uint f);
        public static void Esvaziar(IntPtr h, Action fim) { Fio(delegate { SHEmptyRecycleBin(h, null, 0); fim(); }); } // o Windows pergunta antes
        public static void Verbo(string p, string verbo) { Apps.Fora(delegate { try { ProcessStartInfo i = new ProcessStartInfo(p); i.Verb = verbo; i.UseShellExecute = true; using (Process.Start(i)) { } } catch (System.ComponentModel.Win32Exception e) { if (e.NativeErrorCode != 1223) Registro.Erro("verbo " + verbo, e); } catch (Exception e) { Registro.Erro("verbo " + verbo, e); } }); }
        public static bool Tem(string ext, string verbo) { try { using (RegistryKey k = Registry.ClassesRoot.OpenSubKey(ext)) { string t = k == null ? null : k.GetValue(null) as string; foreach (string r in new[] { t, "SystemFileAssociations\\" + ext }) if (!string.IsNullOrEmpty(r)) using (RegistryKey v = Registry.ClassesRoot.OpenSubKey(r + "\\shell\\" + verbo)) if (v != null) return true; } } catch (Exception) { } return false; }
        // Ejeta um pendrive
        public static void Ejetar(string disco) { Fio(delegate { Cada(17, delegate(object x) { if (!string.Equals(Ler(x, "Path") as string, disco, StringComparison.OrdinalIgnoreCase)) return true; Chamar(x, "InvokeVerb", "Eject"); Thread.Sleep(3000); return false; }); }); }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct SHFI { public IntPtr ic; public int i; public uint a; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string nome; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string tipo; }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SHGetFileInfo(string p, uint a, ref SHFI i, int t, uint f); static readonly Dictionary<string, string> tipos = new Dictionary<string, string>();
        // "Documento do Word", "Imagem JPEG"...
        public static string Tipo(ItemArq i) { if (i.Pasta) return i.Caminho.Length <= 3 ? "Disco" : "Pasta"; string e = i.Ext, r; lock (tipos) { if (tipos.TryGetValue(e, out r)) return r; SHFI f = new SHFI(); SHGetFileInfo("a" + e, 0x80, ref f, Marshal.SizeOf(typeof(SHFI)), 0x410); r = string.IsNullOrEmpty(f.tipo) ? "Arquivo " + e.TrimStart('.').ToUpperInvariant() : f.tipo; tipos[e] = r; return r; } }

        // ---------- "Novo": os mesmos tipos que o Windows oferece ----------
        public class Modelo { public string Ext, Nome, Copia; public byte[] Dados; }
        static List<Modelo> modelos; static readonly string[] EXTS = { ".docx", ".xlsx", ".pptx", ".txt", ".rtf", ".md", ".html", ".csv", ".json", ".bat", ".ps1", ".py", ".js", ".cs", ".psd", ".odt", ".ods", ".bmp", ".accdb", ".pub" };
        public static List<Modelo> Modelos()
        {
            if (modelos != null) return modelos; List<Modelo> l = new List<Modelo>();
            foreach (string e in EXTS) try
                {
                    if (e == ".txt") { l.Add(new Modelo { Ext = e, Nome = "Documento de texto" }); continue; } if (e == ".md") { l.Add(new Modelo { Ext = e, Nome = "Anotação Markdown" }); continue; }
                    using (RegistryKey k = Registry.ClassesRoot.OpenSubKey(e))
                    {
                        if (k == null) continue; List<string> onde = new List<string> { "ShellNew" }; foreach (string s in k.GetSubKeyNames()) onde.Add(s + "\\ShellNew");
                        foreach (string s in onde) using (RegistryKey n = k.OpenSubKey(s))
                            {
                                if (n == null) continue; Modelo m = new Modelo(); m.Ext = e; m.Nome = Tipo(new ItemArq { Ext = e, Caminho = "a" }); object d = n.GetValue("Data"); string f = n.GetValue("FileName") as string; m.Dados = d as byte[] ?? (d is string ? Encoding.Default.GetBytes((string)d) : null);
                                if (!string.IsNullOrEmpty(f)) { foreach (string b in new[] { "", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "ShellNew"), Environment.GetFolderPath(Environment.SpecialFolder.CommonTemplates) }) { string p = Path.IsPathRooted(f) ? f : b == "" ? null : Path.Combine(b, f); if (p != null && File.Exists(p)) { m.Copia = p; break; } } } if (m.Copia == null && m.Dados == null && n.GetValue("NullFile") == null) continue; l.Add(m); break;
                            }
                    }
                }
                catch (Exception) { } return modelos = l;
        }
        public static string Criar(Modelo m, string pasta) { string p = Livre(pasta, "Novo " + m.Nome.ToLower().Replace("documento de texto", "documento de texto"), m.Ext); if (m.Copia != null) { File.Copy(m.Copia, p); File.SetAttributes(p, FileAttributes.Normal); } else File.WriteAllBytes(p, m.Dados ?? new byte[0]); return p; }
        public static string Livre(string pasta, string nome, string ext) { foreach (char c in Path.GetInvalidFileNameChars()) nome = nome.Replace(c, ' '); string p = Path.Combine(pasta, nome + ext); for (int i = 2; File.Exists(p) || Directory.Exists(p); i++) p = Path.Combine(pasta, nome + " (" + i + ")" + ext); return p; }

        // ---------- O menu completo do Windows ----------
        // Ele carrega partes de outros programas (antivirus, compactadores...). Por isso roda num processo so dele: se uma delas falhar, a barra nem percebe
        [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int p);
        public static void Menu(int x, int y, string pasta, IList<string> itens, Action<int> fim)
        {
            string arq = Path.Combine(Path.GetTempPath(), "celestia-menu-" + Guid.NewGuid().ToString("n") + ".txt"); List<string> l = new List<string> { pasta }; l.AddRange(itens); Apps.Fora(delegate
            {
                int c = -1; try { File.WriteAllLines(arq, l.ToArray(), Encoding.UTF8); ProcessStartInfo i = new ProcessStartInfo(Sistema.Programa, "/menuwindows " + x + " " + y + " \"" + arq + "\""); i.UseShellExecute = false; using (Process p = Process.Start(i)) { AllowSetForegroundWindow(p.Id); p.WaitForExit(); c = p.ExitCode; } } catch (Exception e) { Registro.Erro("menu do Windows", e); } finally { try { File.Delete(arq); } catch (Exception) { } } fim(c);
            });
        }
        [ComImport, Guid("000214E6-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IShellFolder
        {
            void ParseDisplayName(); void EnumObjects(); void BindToObject(); void BindToStorage(); void CompareIDs();
            [PreserveSig] int CreateViewObject(IntPtr h, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o); void GetAttributesOf();
            [PreserveSig] int GetUIObjectOf(IntPtr h, uint n, [MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 1)] IntPtr[] l, ref Guid iid, IntPtr r, [MarshalAs(UnmanagedType.IUnknown)] out object o);
        }
        [ComImport, Guid("000214e4-0000-0000-c000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IContextMenu { [PreserveSig] int QueryContextMenu(IntPtr m, uint i, uint de, uint ate, uint f); [PreserveSig] int InvokeCommand(ref CMINFO i); [PreserveSig] int GetCommandString(IntPtr id, uint t, IntPtr r, [MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, uint n); }
        [ComImport, Guid("000214f4-0000-0000-c000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IContextMenu2 { void Q(); void I(); void G(); [PreserveSig] int HandleMenuMsg(uint m, IntPtr w, IntPtr l); }
        [ComImport, Guid("bcfce0a0-ec17-11d0-8d10-00a0c90f2719"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IContextMenu3 { void Q(); void I(); void G(); [PreserveSig] int HandleMenuMsg(uint m, IntPtr w, IntPtr l); [PreserveSig] int HandleMenuMsg2(uint m, IntPtr w, IntPtr l, out IntPtr r); }
        [StructLayout(LayoutKind.Sequential)] struct CMINFO { public int cb, mask; public IntPtr h, verbo; [MarshalAs(UnmanagedType.LPStr)] public string par; [MarshalAs(UnmanagedType.LPStr)] public string dir; public int mostra, tecla; public IntPtr ic; [MarshalAs(UnmanagedType.LPStr)] public string tit; public IntPtr verboW; [MarshalAs(UnmanagedType.LPWStr)] public string parW; [MarshalAs(UnmanagedType.LPWStr)] public string dirW; [MarshalAs(UnmanagedType.LPWStr)] public string titW; public int x, y; }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHParseDisplayName(string n, IntPtr bc, out IntPtr pidl, uint a, out uint b); [DllImport("shell32.dll")] static extern int SHBindToParent(IntPtr p, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o, out IntPtr filho); [DllImport("shell32.dll")] static extern int SHBindToObject(IntPtr f, IntPtr pidl, IntPtr bc, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o);
        [DllImport("user32.dll")] static extern IntPtr CreatePopupMenu(); [DllImport("user32.dll")] static extern bool DestroyMenu(IntPtr m); [DllImport("user32.dll")] static extern int TrackPopupMenuEx(IntPtr m, uint f, int x, int y, IntPtr h, IntPtr t); [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
        // No processo separado. Devolve 7 quando a pessoa escolheu Renomear, que o explorador faz do jeito dele
        public static int MenuAqui(int x, int y, string arq)
        {
            string[] l = File.ReadAllLines(arq, Encoding.UTF8); if (l.Length == 0) return 1; Guid iF = typeof(IShellFolder).GUID, iM = typeof(IContextMenu).GUID; object pai = null, o = null; uint z; IntPtr[] filhos = new IntPtr[l.Length - 1];
            if (filhos.Length == 0) { IntPtr p; if (SHParseDisplayName(l[0], IntPtr.Zero, out p, 0, out z) != 0 || SHBindToObject(IntPtr.Zero, p, IntPtr.Zero, ref iF, out pai) != 0) return 2; }
            else for (int i = 0; i < filhos.Length; i++) { IntPtr p, f; if (SHParseDisplayName(l[i + 1], IntPtr.Zero, out p, 0, out z) != 0) return 2; object q; if (SHBindToParent(p, ref iF, out q, out f) != 0) return 2; if (i == 0) pai = q; filhos[i] = f; }
            HwndSourceParameters hp = new HwndSourceParameters("Menu do Windows", 1, 1); hp.WindowStyle = unchecked((int)0x80000000); hp.ExtendedWindowStyle = 0x80 | 8; hp.PositionX = x; hp.PositionY = y; using (HwndSource s = new HwndSource(hp))
            {
                IntPtr h = s.Handle; int r = filhos.Length == 0 ? ((IShellFolder)pai).CreateViewObject(h, ref iM, out o) : ((IShellFolder)pai).GetUIObjectOf(h, (uint)filhos.Length, filhos, ref iM, IntPtr.Zero, out o); if (r != 0 || o == null) return 3; IContextMenu m = (IContextMenu)o; IContextMenu2 m2 = o as IContextMenu2; IContextMenu3 m3 = o as IContextMenu3;
                s.AddHook(delegate(IntPtr hw, int msg, IntPtr w, IntPtr lp, ref bool ok) { if (msg == 0x117 || msg == 0x2B || msg == 0x2C || msg == 0x120) { IntPtr res = IntPtr.Zero; if (m3 != null) { if (m3.HandleMenuMsg2((uint)msg, w, lp, out res) == 0) ok = true; } else if (m2 != null && m2.HandleMenuMsg((uint)msg, w, lp) == 0) ok = true; return res; } return IntPtr.Zero; });
                IntPtr me = CreatePopupMenu(); bool sh = (NatJ.GetAsyncKeyState(0x10) & 0x8000) != 0; m.QueryContextMenu(me, 0, 1, 0x7FFF, (uint)(0x10 | (sh ? 0x100 : 0))); NatJ.SetForegroundWindow(h); int c = TrackPopupMenuEx(me, 0x100 | 2, x, y, h, IntPtr.Zero); PostMessage(h, 0, IntPtr.Zero, IntPtr.Zero); if (c <= 0) { DestroyMenu(me); return 0; }
                StringBuilder v = new StringBuilder(260); try { m.GetCommandString(new IntPtr(c - 1), 4, IntPtr.Zero, v, 260); } catch (Exception) { } if (v.ToString() == "rename") { DestroyMenu(me); return 7; }
                CMINFO i = new CMINFO(); i.cb = Marshal.SizeOf(typeof(CMINFO)); i.mask = 0x4000 | 0x20000000 | 0x100; i.h = h; i.verbo = i.verboW = new IntPtr(c - 1); i.dirW = i.dir = Directory.Exists(l[0]) ? l[0] : null; i.mostra = 1; i.x = x; i.y = y; m.InvokeCommand(ref i);
                // Alguns comandos continuam depois de responder (propriedades, por exemplo): espera enquanto houver uma janela deste processo aberta
                DateTime ini = DateTime.Now; DispatcherFrame f = new DispatcherFrame(); DispatcherTimer t = new DispatcherTimer(); t.Interval = TimeSpan.FromMilliseconds(400); t.Tick += delegate { if ((DateTime.Now - ini).TotalSeconds > 2 && !Janela(h)) { t.Stop(); f.Continue = false; } }; t.Start(); Dispatcher.PushFrame(f); DestroyMenu(me); return 0;
            }
        }
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);
        static bool Janela(IntPtr eu) { bool tem = false; uint meu = (uint)Process.GetCurrentProcess().Id; Nat.EnumWindows(delegate(IntPtr h, IntPtr l) { uint p; if (h != eu && Nat.IsWindowVisible(h) && GetWindowThreadProcessId(h, out p) != 0 && p == meu) { tem = true; return false; } return true; }, IntPtr.Zero); return tem; }

        // ---------- Compactar, com o leitor de .zip do proprio .NET ----------
        public static void Zipar(IList<string> itens, string destino, Action<int> andou, Action<string> fim)
        {
            Thread t = new Thread(delegate()
            {
                string tmp = destino + ".parcial", erro = null; try
                {
                    List<string[]> l = new List<string[]>(); long total = 0, feito = 0; int ult = -1; foreach (string p in itens) Juntar(p, Path.GetFileName(p.TrimEnd('\\')), l, ref total); Assembly af = Assembly.Load("System.IO.Compression.FileSystem, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089"), ac = Assembly.Load("System.IO.Compression, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089"); Type modo = ac.GetType("System.IO.Compression.ZipArchiveMode");
                    object z = af.GetType("System.IO.Compression.ZipFile").GetMethod("Open", new[] { typeof(string), modo }).Invoke(null, new object[] { tmp, Enum.ToObject(modo, 1) });
                    using ((IDisposable)z) { MethodInfo cria = z.GetType().GetMethod("CreateEntry", new[] { typeof(string) }); byte[] b = new byte[131072]; foreach (string[] x in l) { object e = cria.Invoke(z, new object[] { x[1] }); if (x[0] == null) continue; DateTime d = File.GetLastWriteTime(x[0]); if (d.Year >= 1980 && d.Year < 2107) e.GetType().GetProperty("LastWriteTime").SetValue(e, new DateTimeOffset(d), null); using (Stream para = (Stream)e.GetType().GetMethod("Open").Invoke(e, null)) using (FileStream de = new FileStream(x[0], FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) { int n; while ((n = de.Read(b, 0, b.Length)) > 0) { para.Write(b, 0, n); feito += n; int v = total > 0 ? (int)Math.Min(100, feito * 100 / total) : 100; if (v != ult) andou(ult = v); } } } }
                    File.Move(tmp, destino);
                }
                catch (Exception e) { while (e.InnerException != null) e = e.InnerException; erro = e.Message; Registro.Erro("compactar", e); try { File.Delete(tmp); } catch (Exception) { } } fim(erro);
            }); t.IsBackground = true; t.Start();
        }
        static void Juntar(string p, string nome, List<string[]> l, ref long total)
        {
            if (File.Exists(p)) { l.Add(new[] { p, nome }); total += new FileInfo(p).Length; return; } DirectoryInfo d = new DirectoryInfo(p); if (!d.Exists || (d.Attributes & FileAttributes.ReparsePoint) != 0) return; bool tem = false; foreach (FileSystemInfo x in d.GetFileSystemInfos()) { tem = true; Juntar(x.FullName, nome + "/" + x.Name, l, ref total); } if (!tem) l.Add(new[] { null, nome + "/" });
        }
    }

    // ---------- Desfazer e refazer ----------
    // Cada operacao guarda so o que ela mesma fez. Desfazer uma copia manda as copias para a Lixeira; nada e apagado de vez
    public static class Desfeitos
    {
        class Passo { public string Nome; public Action<Action> Volta, Vai; }
        static readonly LinkedList<Passo> atras = new LinkedList<Passo>(), frente = new LinkedList<Passo>(); static bool ocupado;
        static void Por(string nome, Action<Action> volta, Action<Action> vai) { lock (atras) { atras.AddLast(new Passo { Nome = nome, Volta = volta, Vai = vai }); while (atras.Count > 50) atras.RemoveFirst(); frente.Clear(); } }
        public static string Nome(bool volta) { lock (atras) { LinkedList<Passo> l = volta ? atras : frente; return l.Count == 0 ? null : l.Last.Value.Nome; } }
        public static bool Fazer(bool volta, Action fim)
        {
            Passo p; lock (atras) { LinkedList<Passo> l = volta ? atras : frente; if (ocupado || l.Count == 0) return false; ocupado = true; p = l.Last.Value; l.RemoveLast(); } Action pronto = delegate { lock (atras) { ocupado = false; (volta ? frente : atras).AddLast(p); } fim(); }; (volta ? p.Volta : p.Vai)(pronto); return true;
        }
        static bool Ha(string p) { return File.Exists(p) || Directory.Exists(p); }
        public static void Colar(IntPtr h, IList<string> de, string pasta, bool mover, Action fim)
        {
            List<string> l = new List<string>(de); Dictionary<string, string> par = new Dictionary<string, string>(); HashSet<string> antes = new HashSet<string>(StringComparer.OrdinalIgnoreCase); bool mesma = l.Count > 0 && string.Equals(Path.GetDirectoryName(l[0].TrimEnd('\\')), pasta.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase); try { if (mesma && !mover) foreach (string s in Directory.GetFileSystemEntries(pasta)) antes.Add(s); } catch (Exception) { }
            foreach (string s in l) { string p = Path.Combine(pasta, Path.GetFileName(s.TrimEnd('\\'))); if (!Ha(p)) par[s] = p; }
            Disco.Colar(h, l, pasta, mover, delegate
            {
                List<string> novos = new List<string>(); Dictionary<string, string> foi = new Dictionary<string, string>(); foreach (KeyValuePair<string, string> x in par) if (Ha(x.Value) && (!mover || !Ha(x.Key))) { foi[x.Key] = x.Value; novos.Add(x.Value); }
                if (mesma && !mover) try { foreach (string s in Directory.GetFileSystemEntries(pasta)) if (!antes.Contains(s) && l.Exists(delegate(string q) { return Path.GetFileName(s).StartsWith(Path.GetFileNameWithoutExtension(q), StringComparison.OrdinalIgnoreCase); })) novos.Add(s); } catch (Exception) { }
                if (novos.Count > 0) { if (mover) Por("mover", delegate(Action ok) { Mudar(h, foi, true, ok); }, delegate(Action ok) { Mudar(h, foi, false, ok); }); else Por("copiar", delegate(Action ok) { Disco.Guardar(h, novos, ok); }, delegate(Action ok) { Disco.Colar(h, l, pasta, false, ok); }); } fim();
            });
        }
        static void Mudar(IntPtr h, Dictionary<string, string> foi, bool volta, Action ok)
        {
            Dictionary<string, List<string>> g = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase); foreach (KeyValuePair<string, string> x in foi) { string de = volta ? x.Value : x.Key, para = Path.GetDirectoryName((volta ? x.Key : x.Value).TrimEnd('\\')); if (!Ha(de)) continue; List<string> l; if (!g.TryGetValue(para, out l)) g[para] = l = new List<string>(); l.Add(de); }
            Queue<KeyValuePair<string, List<string>>> f = new Queue<KeyValuePair<string, List<string>>>(g); Action prox = null; prox = delegate { if (f.Count == 0) { ok(); return; } KeyValuePair<string, List<string>> x = f.Dequeue(); Disco.Colar(h, x.Value, x.Key, true, prox); }; prox();
        }
        public static void Renomear(IntPtr h, string de, string novo, Action fim) { string para = Path.Combine(Path.GetDirectoryName(de), novo); Disco.Renomear(h, de, novo, delegate { if (Ha(para) && (!Ha(de) || string.Equals(de, para, StringComparison.OrdinalIgnoreCase))) Por("renomear", delegate(Action ok) { Disco.Renomear(h, para, Path.GetFileName(de), ok); }, delegate(Action ok) { Disco.Renomear(h, de, novo, ok); }); fim(); }); }
        // Muitos de uma vez, sem nunca passar por cima de outro arquivo
        public static void Varios(List<string[]> l, Action<int> fim)
        {
            Apps.Fora(delegate { List<string[]> foi = Trocar(l, false); if (foi.Count > 0) Por("renomear " + foi.Count + " itens", delegate(Action ok) { Apps.Fora(delegate { Trocar(foi, true); ok(); }); }, delegate(Action ok) { Apps.Fora(delegate { Trocar(foi, false); ok(); }); }); fim(foi.Count); });
        }
        // Em duas voltas: "2.jpg" pode virar "1.jpg" mesmo com um "1.jpg" que tambem vai mudar de nome
        static List<string[]> Trocar(List<string[]> l, bool volta)
        {
            List<string[]> meio = new List<string[]>(), foi = new List<string[]>(); foreach (string[] x in l) { string de = x[volta ? 1 : 0], para = x[volta ? 0 : 1], t = de + "." + Guid.NewGuid().ToString("n").Substring(0, 8) + ".tmp"; if (!Ha(de)) continue; try { Passar(de, t); meio.Add(new[] { de, t, para }); } catch (Exception e) { Registro.Erro("renomear varios", e); } }
            foreach (string[] x in meio) { bool ok = false; if (!Ha(x[2])) try { Passar(x[1], x[2]); ok = true; } catch (Exception e) { Registro.Erro("renomear varios", e); } if (ok) foi.Add(volta ? new[] { x[2], x[0] } : new[] { x[0], x[2] }); else try { Passar(x[1], x[0]); } catch (Exception e) { Registro.Erro("renomear varios: ficou como " + x[1], e); } } return foi;
        }
        static void Passar(string a, string b) { if (Directory.Exists(a)) Directory.Move(a, b); else File.Move(a, b); }
        public static void Excluir(IntPtr h, IList<string> l, bool deVez, Action fim)
        {
            List<string> q = new List<string>(l); Disco.Excluir(h, q, deVez, delegate { List<string> foi = q.FindAll(delegate(string p) { return !Ha(p); }); if (!deVez && foi.Count > 0) Por("excluir", delegate(Action ok) { Casca.Fio(delegate { try { Casca.Restaurar(foi, true); } finally { ok(); } }); }, delegate(Action ok) { Disco.Guardar(h, foi, ok); }); fim(); });
        }
        public static void Criou(IntPtr h, string p) { if (p == null) return; bool pasta = Directory.Exists(p); Por("criar " + Path.GetFileName(p), delegate(Action ok) { Disco.Guardar(h, new[] { p }, ok); }, delegate(Action ok) { Casca.Fio(delegate { try { Casca.Restaurar(new[] { p }, true); } finally { ok(); } }); }); }
    }
}
