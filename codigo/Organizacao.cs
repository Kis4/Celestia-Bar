// Arrumacao da pasta do programa: leva as ferramentas para uma pasta so, com nomes curtos, em quem ja usava uma versao antiga.
// As configuracoes nao entram aqui: config.json, visuais, registros e Personalizado.cs ficam onde sempre estiveram.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace BarraLateral
{
    public static class Organizacao
    {
        public const string PASTA = "ferramentas", BARRA = "Barra do Windows", LOGIN = "Tela de login", OTIMIZA = "Otimizacao do PC";
        static readonly string[][] PASTAS = { new[] { "Barra do windows", BARRA }, new[] { "Tela de login", LOGIN }, new[] { "Otimizacao", OTIMIZA } };
        static readonly string[][] NOMES =
        {
            new[] { "Esconder barra do Windows.bat", "Esconder.bat" }, new[] { "Remover barra do Windows de vez.bat", "Remover.bat" }, new[] { "Restaurar barra do Windows.bat", "Restaurar.bat" },
            new[] { "Ligar ao iniciar o PC.bat", "Ativar ao ligar o PC.bat" }, new[] { "Voltar para a tela do Windows.bat", "Desativar.bat" },
            new[] { "Otimizar o PC.bat", "Otimizar.bat" }, new[] { "Desfazer otimizacao.bat", "Desfazer.bat" }
        };
        static readonly string[][] RAIZ = { new[] { "Compilar e abrir.bat", "Instalar.bat" }, new[] { "Fechar barra.bat", "Encerrar.bat" } };

        // O arquivo no lugar novo ou, se a arrumacao ainda nao aconteceu, no antigo. Nulo se nao estiver em nenhum
        public static string Ferramenta(string pasta, string nome)
        {
            string a = Path.Combine(Registro.Pasta, PASTA, pasta, nome); if (File.Exists(a)) return a;
            foreach (string[] p in PASTAS) if (p[1] == pasta) foreach (string[] n in NOMES) if (n[1] == nome) { a = Path.Combine(Registro.Pasta, p[0], n[0]); if (File.Exists(a)) return a; } return null;
        }

        // So depois de a barra estar no ar: se a versao nova nao abrisse, a antiga ainda acharia tudo no lugar dela
        public static void Arrumar() { Thread t = new Thread(delegate() { Thread.Sleep(8000); try { Agora(Registro.Pasta, Registro.Diario); } catch (Exception e) { Registro.Erro("arrumar a pasta", e); } }); t.IsBackground = true; t.Priority = ThreadPriority.Lowest; t.Start(); }

        public static int Agora(string raiz, string diario)
        {
            int n = 0; string guarda = Path.Combine(diario, "antes-da-organizacao"); foreach (string[] p in PASTAS)
            {
                string de = Path.Combine(raiz, p[0]), para = Path.Combine(raiz, PASTA, p[1]); if (!Directory.Exists(de)) continue;
                foreach (string f in Directory.GetFiles(de)) { string nome = Path.GetFileName(f); if (Levar(f, Path.Combine(para, Novo(NOMES, nome)), Path.Combine(guarda, p[0], nome), true)) n++; }
                if (Directory.GetFileSystemEntries(de).Length == 0) try { Directory.Delete(de); } catch (IOException) { } // aberta em algum programa: sai na proxima vez
            }
            foreach (string[] r in RAIZ) { string f = Path.Combine(raiz, r[0]); if (File.Exists(f) && Levar(f, Path.Combine(raiz, r[1]), Path.Combine(guarda, r[0]), false)) n++; }
            // Os arquivos .bat viraram botoes nas configuracoes. Saem da pasta, com uma copia guardada
            foreach (string[] r in RAIZ) n += Tirar(raiz, r[1], guarda); n += Tirar(raiz, "Configuracoes.bat", guarda);
            foreach (string[] p in PASTAS) if (Directory.Exists(Path.Combine(raiz, PASTA, p[1])) && Directory.GetFiles(Path.Combine(raiz, PASTA, p[1]), "*.ps1").Length > 0) foreach (string[] x in NOMES) n += Tirar(Path.Combine(raiz, PASTA, p[1]), x[1], Path.Combine(guarda, p[1]));
            if (n > 0) Registro.Nota("organizacao.txt", n + " arquivos no lugar novo; os originais estao em registros\\antes-da-organizacao"); return n;
        }
        static string Garantir(string d) { Directory.CreateDirectory(d); return d; }
        static int Tirar(string pasta, string nome, string guarda) { string f = Path.Combine(pasta, nome); try { if (!File.Exists(f)) return 0; File.Copy(f, Path.Combine(Garantir(guarda), nome), true); File.SetAttributes(f, FileAttributes.Normal); File.Delete(f); return 1; } catch (IOException) { return 0; } catch (UnauthorizedAccessException) { return 0; } }
        static string Novo(string[][] l, string nome) { foreach (string[] x in l) if (string.Equals(x[0], nome, StringComparison.OrdinalIgnoreCase)) return x[1]; return nome; }

        // Guarda uma copia, escreve no lugar novo e so entao tira do antigo
        static bool Levar(string de, string para, string copia, bool funda)
        {
            try
            {
                bool roteiro = de.EndsWith(".bat", StringComparison.OrdinalIgnoreCase) || de.EndsWith(".ps1", StringComparison.OrdinalIgnoreCase); if (File.Exists(para) && !roteiro) return false; // os dados para desfazer nunca sao trocados
                Directory.CreateDirectory(Path.GetDirectoryName(copia)); File.Copy(de, copia, true); Directory.CreateDirectory(Path.GetDirectoryName(para));
                if (!File.Exists(para)) File.WriteAllBytes(para, roteiro ? Ajeitar(File.ReadAllBytes(de), funda) : File.ReadAllBytes(de)); File.Delete(de); return true;
            }
            catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; }
        }
        // Os roteiros acham o programa pela pasta de cima, que agora esta um nivel mais longe
        static byte[] Ajeitar(byte[] b, bool funda)
        {
            Encoding e = Encoding.GetEncoding(28591); string t = e.GetString(b); if (funda) { t = Regex.Replace(t, @"(?m)\bcd \.\.(?=\s*$)", @"cd ..\.."); t = t.Replace("\"%~dp0..\"", "\"%~dp0..\\..\""); }
            t = t.Replace("Desfazer otimizacao\"", "Desfazer\""); foreach (string[][] l in new[] { RAIZ, NOMES }) foreach (string[] x in l) t = t.Replace(x[0], x[1]); return e.GetBytes(t);
        }
    }
}
