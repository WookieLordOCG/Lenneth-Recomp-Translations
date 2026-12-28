// Lenneth Recomp : choix de la langue. Une langue = un fichier lenneth-<code>.patch a cote de ce programme (fr, de, es, pt-BR...).
// Ne contient aucun fichier du jeu : le patch ne garde que les differences avec les fichiers d'origine du joueur.
//   Langue.exe                                     fenetre
//   Langue.exe --langue <code>|en|etat --jeu <dossier> sans fenetre
//   Langue.exe --creer <origine> <francais> <patch> [textes du programme] fabrique le patch
using System; using System.Collections.Generic; using System.ComponentModel; using System.Diagnostics; using System.Drawing; using System.Globalization;
using System.IO; using System.IO.Compression; using System.Linq; using System.Security.Cryptography; using System.Text; using System.Windows.Forms;
[assembly: System.Reflection.AssemblyTitle("Lenneth Recomp - Langue")]

class Fiche { public string Nom, En, Fr; public long TailleEn, TailleFr; public int No; public bool Programme { get { return Nom.EndsWith(".exe"); } } }

static class Patch {
    public static string Sha(string f) { using (var s = SHA256.Create()) using (var i = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20)) return Hex(s.ComputeHash(i)); }
    public static string Sha(byte[] b) { using (var s = SHA256.Create()) return Hex(s.ComputeHash(b)); }
    static string Hex(byte[] h) { return BitConverter.ToString(h).Replace("-", "").ToLowerInvariant(); }
    public static List<Fiche> Lire(string patch) {
        var l = new List<Fiche>();
        using (var z = ZipFile.OpenRead(patch)) using (var r = new StreamReader(z.GetEntry("liste.txt").Open(), Encoding.UTF8)) {
            string s; while ((s = r.ReadLine()) != null) { if (s == "") continue; var c = s.Split('|');
                if (Path.IsPathRooted(c[0]) || c[0].Contains("..")) throw new Exception("Patch invalide / Invalid patch");
                l.Add(new Fiche { No = l.Count, Nom = c[0], En = c[1], TailleEn = long.Parse(c[2]), Fr = c[3], TailleFr = long.Parse(c[4]) }); }
        }
        return l;
    }
    // Un fichier francais, a partir de l'original et des differences ; verifie avant d'etre rendu.
    public static byte[] Appliquer(string patch, Fiche f, byte[] a) {
        if (a.LongLength != f.TailleEn || Sha(a) != f.En) throw new Exception(f.Nom + " : original non reconnu / unknown original");
        var n = new byte[f.TailleFr]; int p = 0;
        using (var z = ZipFile.OpenRead(patch)) using (var r = new BinaryReader(new BufferedStream(z.GetEntry("d/" + f.No).Open(), 1 << 16))) {
            while (p < n.Length) {
                int lg = r.ReadInt32(), de = r.ReadInt32();
                if (lg <= 0 || lg > n.Length - p) throw new Exception("Patch invalide / Invalid patch");
                if (de >= 0) Buffer.BlockCopy(a, de, n, p, lg);
                else { int q = 0; while (q < lg) { int k = r.Read(n, p + q, lg - q); if (k <= 0) throw new EndOfStreamException(); q += k; } }
                p += lg;
            }
        }
        if (Sha(n) != f.Fr) throw new Exception(f.Nom + " : verification / check failed");
        return n;
    }
    const int B = 32; const uint M = 16777619;
    static uint H(byte[] b, int o) { uint h = 0; for (int i = 0; i < B; i++) h = h * M + b[o + i]; return h; }
    static void Differences(byte[] a, byte[] n, Stream s) {
        var w = new BinaryWriter(s); int bits = 12; while ((1 << bits) < a.Length / B * 2 && bits < 26) bits++;
        var t = new int[1 << bits]; int dec = 32 - bits;
        for (int o = (a.Length / B - 1) * B; o >= 0; o -= B) t[(H(a, o) * 2654435761u) >> dec] = o + 1;
        uint sortie = 1; for (int i = 0; i < B - 1; i++) sortie *= M;
        int p = 0, lit = 0, decal = 0; uint h = 0; bool frais = true;
        Action<int> vide = delegate(int fin) { if (fin > lit) { w.Write(fin - lit); w.Write(-1); w.Write(n, lit, fin - lit); } };
        while (p < n.Length) {
            int de = -1, lg = 0;
            // meme decalage que la derniere copie, sinon table
            int c = p + decal; if (c >= 0 && c < a.Length) { int k = 0; while (p + k < n.Length && c + k < a.Length && n[p + k] == a[c + k]) k++; if (k >= 12) { de = c; lg = k; } }
            if (de < 0 && p + B <= n.Length) {
                if (frais) { h = H(n, p); frais = false; }
                c = t[(h * 2654435761u) >> dec] - 1;
                if (c >= 0) { int k = 0; while (p + k < n.Length && c + k < a.Length && n[p + k] == a[c + k]) k++;
                    if (k >= B) { de = c; lg = k; while (p > lit && de > 0 && n[p - 1] == a[de - 1]) { p--; de--; lg++; } } }
            }
            if (de >= 0) { vide(p); w.Write(lg); w.Write(de); decal = de - p; p += lg; lit = p; frais = true; }
            else { if (!frais && p + B < n.Length) h = (h - n[p] * sortie) * M + n[p + B]; p++; }
        }
        vide(n.Length); w.Flush();
    }
    public static void Creer(string en, string fr, string patch, string textes) {
        fr = Path.GetFullPath(fr).TrimEnd('\\'); var liste = new StringBuilder(); int no = 0;
        using (var z = ZipFile.Open(patch, ZipArchiveMode.Create)) {
            foreach (var f in Directory.GetFiles(fr, "*", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal)) {
                string rel = f.Substring(fr.Length + 1); byte[] a = File.ReadAllBytes(Path.Combine(en, rel)), n = File.ReadAllBytes(f);
                using (var s = new BufferedStream(z.CreateEntry("d/" + no, CompressionLevel.Optimal).Open(), 1 << 16)) Differences(a, n, s);
                liste.Append(rel + "|" + Sha(a) + "|" + a.Length + "|" + Sha(n) + "|" + n.Length + "\n"); no++;
            }
            if (textes != null) {
                var l = File.ReadAllLines(textes, Encoding.UTF8).Where(x => x != "" && x[0] != '#').Select(x => x.Split('|')).ToList(); var o = new StringBuilder();
                var p = new Adaptateur(File.ReadAllBytes(Directory.GetFiles(en, "*.exe").Single()), l.Select(c => Adaptateur.Libre(c[0]))); if (!p.Valide) throw new Exception("programme d'origine non lisible");
                foreach (var c in l) o.Append(Math.Max(1, p.Compte(Adaptateur.Libre(c[0]))) + "|" + c[0] + "|" + c[1] + "\n");
                using (var s = z.CreateEntry("programme.txt").Open()) { var b = new UTF8Encoding(false).GetBytes(o.ToString()); s.Write(b, 0, b.Length); }
            }
            using (var s = z.CreateEntry("liste.txt").Open()) { var b = new UTF8Encoding(false).GetBytes(liste.ToString()); s.Write(b, 0, b.Length); }
        }
    }
}

// Traduit les textes d'un programme du portage d'une autre version : ils vont dans une section ajoutee a la fin et leurs appels y sont rediriges.
// Dans le doute (texte plus frequent que prevu, lu par morceaux...), le texte reste en anglais ; si trop de textes manquent, le programme n'est pas touche.
class Texte { public string En, Tr; public int Prevu; }
class Adaptateur {
    readonly byte[] b; readonly int e, n, tab, opt; readonly uint sa, fa; readonly ulong ba; readonly List<uint[]> sec = new List<uint[]>(); readonly List<string> noms = new List<string>();
    public readonly bool Valide, Deja; public int Faits;
    readonly Dictionary<string, List<uint>> ou = new Dictionary<string, List<uint>>(StringComparer.Ordinal); readonly Dictionary<uint, List<int>> ptr = new Dictionary<uint, List<int>>(), appels = new Dictionary<uint, List<int>>(); readonly HashSet<string> douteux = new HashSet<string>(StringComparer.Ordinal);
    const string INTERNE = "Extras\0Licenses\0Tips\0Achievements\0Cloud Sync\0"; // noms internes homonymes, a ne pas toucher
    static readonly Encoding L = Encoding.GetEncoding(28591);
    uint U(int o) { return BitConverter.ToUInt32(b, o); }
    int Off(uint r) { foreach (var s in sec) if (r >= s[0] && r < s[0] + Math.Min(s[1], s[2])) return (int)(r - s[0] + s[3]); return -1; }
    public static List<Texte> Textes(string patch) {
        var l = new List<Texte>(); using (var z = ZipFile.OpenRead(patch)) { var x = z.GetEntry("programme.txt"); if (x == null) return l;
            using (var r = new StreamReader(x.Open(), Encoding.UTF8)) { string s; while ((s = r.ReadLine()) != null) { var c = s.Split('|'); if (c.Length == 3) l.Add(new Texte { Prevu = int.Parse(c[0]), En = Libre(c[1]), Tr = Libre(c[2]) }); } } }
        return l;
    }
    public static string Libre(string s) { return s.Replace('¦', '|').Replace('~', '\n'); }
    public Adaptateur(byte[] exe, IEnumerable<string> textes) {
        b = exe; if (b.Length < 4096 || b[0] != 'M' || b[1] != 'Z') return; e = (int)U(0x3c); if (e < 64 || e > 2048 || U(e) != 0x4550 || BitConverter.ToUInt16(b, e + 4) != 0x8664) return;
        n = BitConverter.ToUInt16(b, e + 6); opt = e + 24; tab = opt + BitConverter.ToUInt16(b, e + 20); if (BitConverter.ToUInt16(b, opt) != 0x20b) return;
        ba = BitConverter.ToUInt64(b, opt + 24); sa = U(opt + 32); fa = U(opt + 36);
        for (int i = 0; i < n; i++) { int o = tab + 40 * i; noms.Add(L.GetString(b, o, 8).TrimEnd('\0')); sec.Add(new[] { U(o + 12), U(o + 8), U(o + 16), U(o + 20) }); if ((ulong)U(o + 20) + U(o + 16) > (ulong)b.Length) return; }
        Deja = noms.Contains(".fr"); int t = noms.IndexOf(".text"), d = noms.IndexOf(".rdata"); if (t < 0 || d < 0 || Deja) return;
        int h = tab + 40 * n; if (h + 40 > U(opt + 60)) return; for (int i = 0; i < 40; i++) if (b[h + i] != 0) return;
        if (U(opt + 112 + 36) != 0) return; // programme signe : ne pas y toucher
        // 1. textes entiers, entre deux zeros
        foreach (var s in textes) ou[s] = new List<uint>(); int lgmax = ou.Keys.Max(x => Encoding.UTF8.GetByteCount(x)); uint[] R = sec[d]; int a0 = (int)R[3], fin = a0 + (int)R[2], deb = -1; var dedans = new Dictionary<uint, uint>(); var nom = new Dictionary<uint, string>();
        var ex = new List<int>(); var q = L.GetBytes(INTERNE); for (int o = a0; o + q.Length <= fin; o++) if (b[o] == q[0]) { int k = 1; while (k < q.Length && b[o + k] == q[k]) k++; if (k == q.Length) ex.Add(o); }
        for (int o = a0; o < fin; o++) if (b[o] == 0) {
            if (deb >= 0 && o > deb && o - deb <= lgmax) { string s = Encoding.UTF8.GetString(b, deb, o - deb); List<uint> l; if (ou.TryGetValue(s, out l) && !ex.Any(x => deb >= x && deb < x + q.Length)) { uint r = (uint)(deb - a0) + R[0]; l.Add(r); nom[r] = s; for (int k = 0; k <= o - deb; k++) dedans[r + (uint)k] = r; } }
            deb = o + 1; }
        // 2. pointeurs
        int ro = Off(U(opt + 112 + 40)); long rf = ro + (long)U(opt + 112 + 44); if (ro < 0 || rf > b.Length) return;
        while (ro + 8 <= rf) { uint pg = U(ro); int bl = (int)U(ro + 4); if (bl < 8 || ro + bl > rf) break;
            for (int k = 8; k + 1 < bl; k += 2) { int w = BitConverter.ToUInt16(b, ro + k); if (w >> 12 != 10) continue; int o = Off(pg + (uint)(w & 4095)); if (o < 0 || o + 8 > b.Length) return; ulong v = BitConverter.ToUInt64(b, o) - ba; uint r; if (v < uint.MaxValue && dedans.TryGetValue((uint)v, out r)) { if (r == (uint)v) Ajoute(ptr, r, o); else douteux.Add(nom[r]); } }
            ro += bl; }
        // 3. appels du code : lea reg,[rip+x] ; toute lecture directe d'un morceau rend le texte douteux
        uint[] T = sec[t]; int c0 = (int)T[3], c1 = c0 + (int)Math.Min(T[1], T[2]) - 4; long bas = R[0], haut = R[0] + (long)R[2];
        for (int o = c0 + 3; o < c1; o++) { if ((b[o - 1] & 0xc7) != 5) continue; long v = (long)(o - c0) + T[0] + 4 + BitConverter.ToInt32(b, o); if (v < bas || v >= haut) continue; uint r; if (!dedans.TryGetValue((uint)v, out r)) continue;
            byte x = b[o - 2]; bool lea = x == 0x8d && (b[o - 3] == 0x48 || b[o - 3] == 0x4c); if (lea && r == (uint)v) Ajoute(appels, r, o); else if (lea || x == 0x8b || x == 0x8a || x == 0x10 || x == 0x28 || x == 0x6f || x == 0xb6 || x == 0xb7 || x == 0x7e || x == 0x6e) douteux.Add(nom[r]); }
        Valide = true;
    }
    static void Ajoute(Dictionary<uint, List<int>> d, uint r, int o) { List<int> l; if (!d.TryGetValue(r, out l)) d[r] = l = new List<int>(); l.Add(o); }
    List<uint> Utiles(string s) { return ou[s].Where(r => ptr.ContainsKey(r) || appels.ContainsKey(r)).ToList(); }
    public int Compte(string s) { return douteux.Contains(s) ? 0 : Utiles(s).Count; }
    bool Sur(Texte t) { int c = Compte(t.En); return c > 0 && c <= t.Prevu; }
    public bool Assez(List<Texte> l) { return Valide && l.Count > 0 && l.Count(Sur) * 10 >= l.Count * 6; }
    static uint Rond(uint x, uint a) { return (x + a - 1) / a * a; }
    public byte[] Traduire(List<Texte> l) {
        if (!Assez(l)) return null; uint va = 0; for (int i = 0; i < n; i++) va = Math.Max(va, Rond(sec[i][0] + Math.Max(sec[i][1], sec[i][2]), sa));
        var m = new MemoryStream(); var place = new Dictionary<string, uint>(StringComparer.Ordinal); int pos = (int)Rond((uint)b.Length, fa); var ptrs = new List<KeyValuePair<int, string>>(); var rel = new List<KeyValuePair<int, string>>(); Faits = 0;
        foreach (var t in l.Where(Sur)) { if (!place.ContainsKey(t.Tr)) { place[t.Tr] = va + (uint)m.Length; var o = Encoding.UTF8.GetBytes(t.Tr + "\0"); m.Write(o, 0, o.Length); } Faits++;
            foreach (var r in Utiles(t.En)) { List<int> x; if (ptr.TryGetValue(r, out x)) foreach (var o in x) ptrs.Add(new KeyValuePair<int, string>(o, t.Tr)); if (appels.TryGetValue(r, out x)) foreach (var o in x) rel.Add(new KeyValuePair<int, string>(o, t.Tr)); } }
        uint vs = (uint)m.Length, brut = Rond(vs, fa); var z = new byte[pos + brut]; Buffer.BlockCopy(b, 0, z, 0, b.Length); Buffer.BlockCopy(m.ToArray(), 0, z, pos, (int)vs);
        Action<int, uint> met = delegate(int o, uint v) { Buffer.BlockCopy(BitConverter.GetBytes(v), 0, z, o, 4); };
        foreach (var p in ptrs) Buffer.BlockCopy(BitConverter.GetBytes(ba + place[p.Value]), 0, z, p.Key, 8);
        uint[] T = sec[noms.IndexOf(".text")]; foreach (var p in rel) met(p.Key, unchecked(place[p.Value] - (uint)(p.Key - T[3] + T[0]) - 4));
        int h = tab + 40 * n; Buffer.BlockCopy(L.GetBytes(".fr"), 0, z, h, 3); met(h + 8, vs); met(h + 12, va); met(h + 16, brut); met(h + 20, (uint)pos); met(h + 36, 0x40000040);
        Buffer.BlockCopy(BitConverter.GetBytes((ushort)(n + 1)), 0, z, e + 6, 2); met(opt + 56, Rond(va + vs, sa));
        // relecture : chaque renvoi tombe sur le bon texte
        Func<ulong, string> lit = delegate(ulong r) { long o = (long)r - va + pos; if (o < pos || o >= z.Length) return null; int k = (int)o; while (z[k] != 0) k++; return Encoding.UTF8.GetString(z, (int)o, k - (int)o); };
        foreach (var p in ptrs) if (lit(BitConverter.ToUInt64(z, p.Key) - ba) != p.Value) return null;
        foreach (var p in rel) if (lit((ulong)((long)(p.Key - T[3] + T[0]) + 4 + BitConverter.ToInt32(z, p.Key))) != p.Value) return null;
        return z;
    }
}

class Langue { public List<Texte> Textes = new List<Texte>(); public string Marque = ""; public string Code, Nom, Patch; public Dictionary<string, Fiche> Fiches = new Dictionary<string, Fiche>(StringComparer.OrdinalIgnoreCase); }

class Bilan { public Dictionary<string, string[]> Etat = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase); public List<string> Inconnus = new List<string>(); public string Active; }

class Bascule {
    readonly string jeu, reserve; public readonly List<Langue> Langues; readonly Dictionary<string, Fiche> originaux = new Dictionary<string, Fiche>(StringComparer.OrdinalIgnoreCase);
    public Action<int, string> Avance = delegate { };
    public static List<Langue> Trouver(string dossier) {
        var l = new List<Langue>();
        foreach (var f in Directory.GetFiles(dossier, "lenneth-*.patch")) {
            string c = Path.GetFileNameWithoutExtension(f).Substring(8), n = c; if (c.ToLowerInvariant() == "en") continue;
            try { n = CultureInfo.GetCultureInfo(c).NativeName; n = n.Substring(0, 1).ToUpper() + n.Substring(1); } catch (CultureNotFoundException) { }
            l.Add(new Langue { Code = c, Nom = n, Patch = f });
        }
        return l;
    }
    public Bascule(string j, List<Langue> l) {
        jeu = j; Langues = l; reserve = Path.Combine(j, "langues", "en"); if (File.Exists(Memoire)) poses.UnionWith(File.ReadAllLines(Memoire));
        foreach (var x in l) { x.Fiches.Clear(); x.Textes = Adaptateur.Textes(x.Patch); x.Marque = Patch.Sha(Encoding.UTF8.GetBytes(string.Join("\n", x.Textes.Select(t => t.Prevu + "|" + t.En + "|" + t.Tr)))).Substring(0, 16); foreach (var f in Patch.Lire(x.Patch)) {
            Fiche o; if (originaux.TryGetValue(f.Nom, out o) && o.En != f.En) throw new Exception("Patchs faits pour des versions differentes du jeu / Patches made for different game versions:\n" + f.Nom);
            originaux[f.Nom] = f; x.Fiches[f.Nom] = f; } }
    }
    public static bool EstJeu(string d) { return File.Exists(Path.Combine(d, "game-data", "libmygame_image.bin")) && Directory.Exists(Path.Combine(d, "game-data", "assets")); }
    string Ici(Fiche f) { return Path.Combine(jeu, f.Nom); }
    string Garde(Fiche f) { return Path.Combine(reserve, f.Nom); }
    // Fichiers poses par cet outil (nom|sha) : une traduction plus ancienne reste reconnue apres la mise a jour d'un patch.
    readonly HashSet<string> poses = new HashSet<string>(StringComparer.OrdinalIgnoreCase); string Memoire { get { return Path.Combine(jeu, "langues", "poses.txt"); } }
    void Note(string nom, string sha) { if (poses.Add(nom + "|" + sha)) { Directory.CreateDirectory(Path.GetDirectoryName(Memoire)); File.AppendAllText(Memoire, nom + "|" + sha + "\n"); } }
    // Programme d'une autre version du portage : original garde dans langues\programme, une ligne « sha pose|langue|textes|sha d'origine » par adaptation.
    string Atelier { get { return Path.Combine(jeu, "langues", "programme"); } }
    string Origine(string sha) { return Path.Combine(Atelier, sha + ".exe"); }
    string[] Adapte(string h) { string l = Path.Combine(Atelier, "liste.txt"); return File.Exists(l) ? File.ReadAllLines(l).Select(x => x.Split('|')).LastOrDefault(x => x.Length == 4 && x[0] == h) : null; }
    readonly HashSet<string> autres = new HashSet<string>(StringComparer.OrdinalIgnoreCase); public string Info = "";
    List<Texte> Modele { get { var l = Langues.FirstOrDefault(x => x.Textes.Count > 0); return l == null ? new List<Texte>() : l.Textes; } }
    bool Programme(Fiche f, string langue) {
        byte[] ici = File.ReadAllBytes(Ici(f)); string h = Patch.Sha(ici); var fait = Adapte(h); byte[] o = ici; string ho = h;
        if (fait != null) { ho = fait[3]; if (!File.Exists(Origine(ho))) return false; o = File.ReadAllBytes(Origine(ho)); if (Patch.Sha(o) != ho) return false; }
        Langue but = Langues.FirstOrDefault(x => x.Code == langue); byte[] n = null; Adaptateur ad = null;
        if (but != null && but.Textes.Count > 0) { ad = new Adaptateur(o, but.Textes.Select(t => t.En).Distinct()); n = ad.Traduire(but.Textes); }
        if (n == null) { if (fait != null) Pose(Ici(f), o, ho); return but == null; }
        if (!File.Exists(Origine(ho)) || Patch.Sha(Origine(ho)) != ho) Pose(Origine(ho), o, ho);
        string hn = Patch.Sha(n); File.AppendAllText(Path.Combine(Atelier, "liste.txt"), hn + "|" + but.Code + "|" + but.Marque + "|" + ho + "\n"); Pose(Ici(f), n, hn);
        Info = "Menu du portage / port menu : " + ad.Faits + " / " + but.Textes.Count; return true;
    }
    // Langues auxquelles correspond le fichier present ; vide : non reconnu. Une langue qui ne touche pas ce fichier garde l'original.
    string[] Etat(Fiche f) {
        var i = new FileInfo(Ici(f)); if (!i.Exists) return new string[0];
        var h = Patch.Sha(i.FullName); var r = new List<string>(); if (h == f.En) r.Add("en");
        foreach (var l in Langues) { Fiche x; if (l.Fiches.TryGetValue(f.Nom, out x) ? x.Fr == h : h == f.En) r.Add(l.Code); }
        if (r.Count == 0 && poses.Contains(f.Nom + "|" + h)) r.Add("?");
        if (r.Count == 0 && f.Programme) {
            var a = Adapte(h); autres.Remove(f.Nom);
            if (a != null) { var l = Langues.FirstOrDefault(x => x.Code == a[1]); r.Add(l != null && l.Marque == a[2] ? l.Code : "?"); autres.Add(f.Nom); }
            else if (Modele.Count > 0 && new Adaptateur(File.ReadAllBytes(i.FullName), Modele.Select(t => t.En).Distinct()).Assez(Modele)) { r.Add("en"); autres.Add(f.Nom); }
        }
        return r.ToArray();
    }
    public Bilan Examiner() {
        var b = new Bilan(); int k = 0; List<string> commun = null;
        foreach (var f in originaux.Values) {
            Avance(100 * k++ / originaux.Count, "Lecture / Reading"); var e = Etat(f); b.Etat[f.Nom] = e;
            if (e.Length == 0) b.Inconnus.Add(f.Nom); else commun = commun == null ? e.ToList() : commun.Intersect(e).ToList();
        }
        b.Active = commun == null || commun.Count == 0 ? null : commun[0]; return b;
    }
    void VerifieFerme() {
        string d = Path.GetFullPath(jeu).TrimEnd('\\') + "\\";
        foreach (var n in new[] { "LennethRecomp", "LennethRecomp-Game" }) foreach (var p in Process.GetProcessesByName(n)) {
            string c = null; try { c = p.MainModule.FileName; } catch { }
            if (c == null || c.StartsWith(d, StringComparison.OrdinalIgnoreCase)) throw new Exception("Fermez d'abord le jeu et son lanceur.\nClose the game and its launcher first.");
        }
    }
    static void Pose(string cible, byte[] b, string sha) {
        Directory.CreateDirectory(Path.GetDirectoryName(cible)); string t = cible + ".langue-tmp"; File.WriteAllBytes(t, b);
        if (Patch.Sha(t) != sha) { File.Delete(t); throw new Exception(cible + " : ecriture / write failed"); }
        if (File.Exists(cible)) File.Replace(t, cible, null); else File.Move(t, cible);
    }
    // Rend les fichiers laisses tels quels (un programme d'une autre version, par exemple).
    public List<string> Mettre(string langue) {
        VerifieFerme(); Langue but = Langues.FirstOrDefault(x => x.Code == langue); if (but == null && langue != "en") throw new Exception("Langue inconnue / Unknown language: " + langue);
        var b = Examiner(); var laisses = new List<string>(); var faire = new List<Fiche>(); Fiche adapter = null;
        // 1. tout verifier avant de toucher a quoi que ce soit
        foreach (var f in originaux.Values) {
            var e = b.Etat[f.Nom];
            if (e.Length == 0) { if (f.Programme) { laisses.Add(f.Nom); continue; } throw new Exception("Fichier non reconnu, rien n'a ete modifie :\nUnknown file, nothing was changed:\n" + f.Nom); }
            if (e.Contains(langue)) continue;
            if (autres.Contains(f.Nom)) { adapter = f; continue; }
            if (!e.Contains("en") && !(File.Exists(Garde(f)) && Patch.Sha(Garde(f)) == f.En)) throw new Exception("L'original de ce fichier manque dans langues\\en, rien n'a ete modifie :\nIts original is missing from langues\\en, nothing was changed:\n" + f.Nom);
            faire.Add(f);
        }
        // 2. mettre les originaux de cote
        foreach (var f in faire) if (b.Etat[f.Nom].Contains("en") && (!File.Exists(Garde(f)) || Patch.Sha(Garde(f)) != f.En)) { Avance(0, "Copie des originaux / Saving originals"); Pose(Garde(f), File.ReadAllBytes(Ici(f)), f.En); }
        // 3. basculer
        int k = 0; string nom = but == null ? "English" : but.Nom;
        foreach (var f in faire) {
            Avance(100 * k++ / faire.Count, nom); byte[] a = File.ReadAllBytes(Garde(f)); Fiche x; Note(f.Nom, but != null && but.Fiches.TryGetValue(f.Nom, out x) ? x.Fr : f.En);
            if (but != null && but.Fiches.TryGetValue(f.Nom, out x)) Pose(Ici(f), Patch.Appliquer(but.Patch, x, a), x.Fr); else Pose(Ici(f), a, f.En);
        }
        if (adapter != null) { Avance(99, "Menu du portage / Port menu"); if (!Programme(adapter, langue)) laisses.Add(adapter.Nom); }
        Avance(100, ""); return laisses;
    }
}

class Fenetre : Form {
    readonly List<Langue> langues; string jeu; readonly Label etat = new Label(), dossier = new Label(); readonly ProgressBar barre = new ProgressBar();
    readonly Dictionary<string, Button> boutons = new Dictionary<string, Button>(); readonly Panel zone = new Panel(); readonly BackgroundWorker w = new BackgroundWorker { WorkerReportsProgress = true };
    static readonly Color Nuit = Color.FromArgb(22, 26, 44), Or = Color.FromArgb(214, 188, 128), Clair = Color.FromArgb(232, 232, 240);
    public Fenetre(List<Langue> l0, string j) {
        langues = l0; jeu = j; Text = "Lenneth Recomp - Langue / Language"; var tous = langues.Select(q => new { q.Code, q.Nom }).Concat(new[] { new { Code = "en", Nom = "English" } }).OrderBy(q => q.Nom, StringComparer.CurrentCultureIgnoreCase).ToList();
        int rangs = (tous.Count + 1) / 2, vus = Math.Min(rangs, 6), bas = 108 + vus * 70 + 6; ClientSize = new Size(520, bas + 78); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen; BackColor = Nuit; ForeColor = Clair; Font = new Font("Segoe UI", 10f); AutoScaleMode = AutoScaleMode.Dpi;
        var t = new Label { Text = "Langue du jeu / Game language", Font = new Font("Georgia", 15f), ForeColor = Or, Bounds = new Rectangle(20, 16, 480, 32) };
        etat.SetBounds(20, 54, 480, 44);
        zone.SetBounds(20, 108, 500, vus * 70); zone.AutoScroll = rangs > vus; int no = 0;
        foreach (var q in tous) {
            string code = q.Code; var b = new Button { Text = q.Nom, FlatStyle = FlatStyle.Flat, Font = new Font("Georgia", q.Nom.Length > 16 ? 10f : 14f), Cursor = Cursors.Hand }; b.SetBounds(no % 2 * 240, no / 2 * 70, 232, 60); no++;
            b.FlatAppearance.BorderColor = Or; b.Click += delegate { Lancer(code); }; boutons[code] = b; zone.Controls.Add(b);
        }
        barre.SetBounds(20, bas, 472, 8);
        dossier.SetBounds(20, bas + 20, 362, 44); dossier.AutoEllipsis = true; dossier.ForeColor = Color.FromArgb(160, 164, 184); dossier.Font = new Font("Segoe UI", 8.5f);
        var autre = new LinkLabel { Text = "Dossier / Folder...", Bounds = new Rectangle(382, bas + 20, 110, 22), LinkColor = Or, TextAlign = ContentAlignment.TopRight };
        Controls.AddRange(new Control[] { t, etat, zone, barre, dossier, autre });
        autre.LinkClicked += delegate { if (!w.IsBusy) Choisir(); };
        w.DoWork += delegate(object s, DoWorkEventArgs e) {
            string l = (string)e.Argument; var b = new Bascule(jeu, langues); b.Avance = delegate(int n, string m) { w.ReportProgress(n, m); };
            var laisses = l == "" ? new List<string>() : b.Mettre(l); e.Result = new object[] { b.Examiner(), laisses, l, b.Info };
        };
        w.ProgressChanged += delegate(object s, ProgressChangedEventArgs e) { barre.Value = Math.Min(100, e.ProgressPercentage); if ((string)e.UserState != "") etat.Text = (string)e.UserState + "..."; };
        w.RunWorkerCompleted += Fini;
        FormClosing += delegate(object s, FormClosingEventArgs e) { if (w.IsBusy) e.Cancel = true; };
        Shown += delegate { if (jeu == null) Choisir(); else Lancer(""); };
        Actif(false);
    }
    void Actif(bool o) { foreach (var b in boutons.Values) b.Enabled = o; }
    void Lancer(string l) { if (w.IsBusy) return; dossier.Text = jeu; Actif(false); w.RunWorkerAsync(l); }
    void Choisir() {
        using (var d = new FolderBrowserDialog { Description = "Dossier de Lenneth Recomp (celui qui contient game-data)\nLenneth Recomp folder (the one with game-data)", ShowNewFolderButton = false }) {
            if (d.ShowDialog(this) != DialogResult.OK) { if (jeu == null) etat.Text = "Choisissez le dossier du jeu.\nChoose the game folder."; return; }
            if (!Bascule.EstJeu(d.SelectedPath)) { MessageBox.Show(this, "Pas de dossier game-data ici : importez d'abord le jeu avec le lanceur.\nNo game-data here: import the game with the launcher first.", Text); return; }
            jeu = d.SelectedPath; Lancer("");
        }
    }
    void Fini(object s, RunWorkerCompletedEventArgs e) {
        barre.Value = 0; Actif(true);
        if (e.Error != null) { etat.Text = "Aucun changement terminé / Not completed"; MessageBox.Show(this, e.Error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
        var r = (object[])e.Result; var b = (Bilan)r[0];
        bool rien = b.Inconnus.Count == b.Etat.Count;
        etat.Text = rien ? "Version du jeu non reconnue.\nUnknown game version." : b.Active == null ? "Installation incomplète : choisissez une langue.\nIncomplete: choose a language." : b.Active == "fr" ? "Le jeu est en français." : b.Active == "en" ? "The game is in English." : "Langue / Language : " + boutons[b.Active].Text;
        if (b.Inconnus.Count > 0 && !rien) etat.Text += "\n" + (b.Inconnus.All(n => n.EndsWith(".exe")) ? "Menu du portage : autre version / port menu: other version" : b.Inconnus.Count + " fichier(s) non reconnu(s) / unknown file(s)");
        else if ((string)r[3] != "") etat.Text += "\n" + r[3];
        foreach (var x in boutons) x.Value.BackColor = x.Key == b.Active ? Color.FromArgb(70, 62, 40) : Nuit;
    }
}

static class Programme {
    [STAThread] static int Main(string[] a) {
        string ici = AppDomain.CurrentDomain.BaseDirectory, patchs = ici, jeu = null, langue = null, journal = null;
        try {
            if ((a.Length == 4 || a.Length == 5) && a[0] == "--creer") { Patch.Creer(a[1], a[2], a[3], a.Length == 5 ? a[4] : null); return 0; }
            for (int i = 0; i + 1 < a.Length; i += 2) { if (a[i] == "--jeu") jeu = a[i + 1]; else if (a[i] == "--langue") langue = a[i + 1]; else if (a[i] == "--patchs") patchs = a[i + 1]; else if (a[i] == "--journal") journal = a[i + 1]; }
            if (jeu == null) foreach (var d in new[] { ici, Path.Combine(ici, "..") }) if (Bascule.EstJeu(d)) { jeu = Path.GetFullPath(d); break; }
            if (langue != null) {
                var b = new Bascule(jeu, Bascule.Trouver(patchs)); var l = langue == "etat" ? new List<string>() : b.Mettre(langue); var e = b.Examiner();
                if (journal != null) File.WriteAllText(journal, "active " + (e.Active ?? "aucune") + " inconnus " + e.Inconnus.Count + " / " + e.Etat.Count + " laisses " + l.Count + (b.Info == "" ? "" : " " + b.Info)); return 0;
            }
            var trouves = Bascule.Trouver(patchs); if (trouves.Count == 0) { MessageBox.Show("Aucun fichier lenneth-xx.patch a cote de ce programme.\nNo lenneth-xx.patch file next to this program."); return 1; }
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); Application.Run(new Fenetre(trouves, jeu)); return 0;
        } catch (Exception x) { if (journal != null) File.WriteAllText(journal, x.Message); else if (langue == null) MessageBox.Show(x.Message); return 1; }
    }
}
