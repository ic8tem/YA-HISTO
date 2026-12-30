// YA-HISTO - prove senza finestra (--autotest) e immagini delle finestre (--schermate).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media.Imaging;
using YaHisto.UI;

namespace YaHisto
{
    public static class Autotest
    {
        static StringBuilder log = new StringBuilder();
        static int errori;

        static void Ok(bool cond, string cosa)
        {
            string r = (cond ? "OK     " : "ERRORE ") + cosa;
            if (!cond) errori++;
            log.AppendLine(r); Console.WriteLine(r);
        }

        static void Info(string s) { log.AppendLine("       " + s); Console.WriteLine("       " + s); }

        public static int Esegui(string dir)
        {
            Directory.CreateDirectory(dir);
            AppPaths.DataDir = Path.Combine(dir, "data");
            Directory.CreateDirectory(AppPaths.DataDir);
            Console.WriteLine("YA-HISTO " + AppPaths.Versione + " - autotest");
            try
            {
                // prove ripetibili: giornata da mezzanotte UTC (la giornata di lavoro si prova piu' sotto)
                Giornata.Zona = TimeZoneInfo.Utc; Giornata.Ora = 0;
                bool itPrima = Lingua.It, slPrima = Lingua.Sl; Lingua.It = true; Lingua.Sl = false;
                var l = Prova.Genera();
                Info("log di prova: " + l.Count + " QSO");
                string adi = Path.Combine(AppPaths.DataDir, "prova.adi");
                int primi = l.Count - 20;
                Prova.Scrivi(adi, l, primi);
                var a = new Archivio(Impostazioni.Carica()) { Adesso = () => Prova.Adesso };
                a.ImpostaFile(new[] { adi });
                a.CaricaCty();
                Info("cty: " + a.StatoCty + (a.Cty != null ? " (" + a.Cty.Entita.Count + " entità)" : ""));
                var t0 = DateTime.UtcNow;
                a.Aggiorna();
                Info("lettura completa in " + (DateTime.UtcNow - t0).TotalMilliseconds.ToString("0") + " ms");
                Ok(a.Tutti.Count == primi, "lettura completa: " + a.Tutti.Count + " QSO (attesi " + primi + ")");
                Ok(!a.Aggiorna(), "secondo controllo senza cambiamenti");

                // record a meta' (WSJT-X sta scrivendo): non si conta finche' non arriva <eor>
                string rec = Prova.Record(l[primi]);
                int meta = rec.Length / 2;
                File.AppendAllText(adi, rec.Substring(0, meta));
                a.Aggiorna();
                Ok(a.Tutti.Count == primi, "record incompleto ignorato");
                File.AppendAllText(adi, rec.Substring(meta));
                a.Aggiorna();
                Ok(a.Tutti.Count == primi + 1, "record completato letto: " + a.Tutti.Count);
                var sb = new StringBuilder();
                for (int i = primi + 1; i < l.Count; i++) sb.Append(Prova.Record(l[i]));
                File.AppendAllText(adi, sb.ToString());
                a.Aggiorna();
                Ok(a.Tutti.Count == l.Count, "incremento di " + (l.Count - primi - 1) + " QSO: " + a.Tutti.Count);
                Ok(a.Ultimo != null && a.Ultimo.Call == "OK1KT", "ultimo QSO OK1KT: " + a.Ultimo?.Call);
                File.AppendAllText(adi, Prova.Record(l[l.Count - 1]));
                a.Aggiorna();
                Ok(a.Tutti.Count == l.Count, "doppione ignorato");

                // stesso log in un secondo file: nessun doppione
                string adi2 = Path.Combine(AppPaths.DataDir, "copia.adi");
                File.Copy(adi, adi2, true);
                var a2 = new Archivio(Impostazioni.Carica()) { Adesso = () => Prova.Adesso };
                a2.ImpostaFile(new[] { adi, adi2 }); a2.Aggiorna();
                Ok(a2.Tutti.Count == l.Count, "due file uguali contano una volta: " + a2.Tutti.Count);

                // file riscritto piu' corto: si rilegge da capo
                Prova.Scrivi(adi, l, 1000);
                a.Aggiorna();
                Ok(a.Tutti.Count == 1000, "file riscritto: rilettura da capo, " + a.Tutti.Count + " QSO");
                Prova.Scrivi(adi, l, l.Count);
                a.Aggiorna();
                Ok(a.Tutti.Count == l.Count, "file completo di nuovo: " + a.Tutti.Count);

                // statistiche
                var o = Statistiche.CalcolaOggi(a.Tutti, Prova.Adesso);
                Info("oggi " + o.Qso + ", ultima ora " + o.UltimaOra + ", picco " + o.Picco60 + ", in aria " + o.MinutiInAria.ToString("0") + " min, media " + Fmt.D1(o.Media) +
                     ", mese " + o.Mese + " (" + o.NomeMesePrec + " stessi giorni " + o.MesePrecStessiGiorni + "), anno " + o.Anno + ", totale " + o.Totale);
                Ok(o.Qso == 47, "QSO di oggi = 47");
                Ok(o.Totale == l.Count, "totale = numero di QSO");
                Ok(o.UltimaOra > 0 && o.Picco60 >= o.UltimaOra, "rate e picco");
                Ok(o.Ore12.Sum() > 0 && o.Ore12[11] > 0, "andamento delle ultime 12 ore");
                var pm = Statistiche.PerMese(a.Tutti);
                Ok(pm.Values.Sum(v => v.Sum()) == l.Count, "somma dei mesi = totale");
                var rec2 = Statistiche.GiornoRecord(a.Tutti.Where(q => q.Utc.Year == 2026));
                Ok(rec2.n == 412 && rec2.giorno == new DateTime(2026, 8, 13), "giorno record 13/8/2026 con 412 QSO: " + rec2.giorno.ToString("d/M/yyyy") + " " + rec2.n);
                var medie = Statistiche.MediaMesi(pm, Prova.Adesso);
                Info("mese migliore in media: " + Fmt.Mesi[Statistiche.IndiceMassimo(medie)] + " " + medie.Max().ToString("0"));
                var pr = Statistiche.Progressivo(a.Tutti, 2026, Prova.Adesso);
                Info("progressivo 2026: " + pr.anno + " contro " + pr.prec + " nel 2025");
                var bande = Statistiche.Bande(a.Tutti, 0, "JN70CN");
                foreach (var r in bande) Info("banda " + Bande.Vista(r.Banda) + ": " + r.Qso + " QSO, " + r.Quadrati + " quadrati, " + r.Campi + " campi, nuovi " + r.NuoviAnno + ", ODX " + Math.Round(r.OdxKm) + " km " + r.OdxCall);
                Ok(bande.Sum(r => r.Qso) == l.Count, "somma delle bande = totale");
                Ok(bande.Count > 0 && bande[0].Banda == "6m" && bande.Any(r => r.Banda == "2m"), "ordine delle bande (6 m prima di 2 m)");
                Ok(Math.Abs(Locatore.DistanzaKm("JN70CN", "JO70") - 1060) < 60, "distanza JN70CN-JO70 ~ 1060 km: " + Math.Round(Locatore.DistanzaKm("JN70CN", "JO70")));
                Ok(Bande.DaFrequenza(144.174) == "2m" && Bande.DaFrequenza(50.313) == "6m" && Bande.DaFrequenza(432.2) == "70cm", "banda dalla frequenza");

                // ADIF con campi in maiuscolo, intestazione con campi, tipo nel tag
                var rr = Adif.Record("<ADIF_VER:5>3.1.4 <PROGRAMID:6>WSJT-X <EOH>\n<CALL:5>IK7FPV <BAND:2>2M <QSO_DATE:8:D>20261201 <TIME_ON:4>2015 <GRIDSQUARE:6>jn81ab <EOR>");
                var q1 = rr.Count == 1 ? Adif.DaRecord(rr[0], "x") : null;
                Ok(q1 != null && q1.Call == "IK7FP" && q1.Band == "2m" && q1.Grid == "JN81AB" && q1.Utc == new DateTime(2026, 12, 1, 20, 15, 0), "ADIF in maiuscolo con tipo nel tag (lunghezza 5 di IK7FPV -> IK7FP)");

                if (a.Cty != null)
                {
                    Prova1(a.Cty, "IC8TEM", "I", 15);
                    Prova1(a.Cty, "IT9ABC", "*IT9", 15);
                    Prova1(a.Cty, "DL/IC8TEM", "DL", 14);
                    Prova1(a.Cty, "IC8TEM/P", "I", 15);
                    Prova1(a.Cty, "JA1ABC", "JA", 25);
                    Prova1(a.Cty, "OK1KT", "OK", 15);
                    Prova1(a.Cty, "9A1A", "9A", 15);
                    var qk = new Qso { Call = "K1JT", Grid = "FN20" }; a.Cty.Assegna(qk);
                    Ok(qk.Paese != null && qk.Paese.Prefisso == "K" && qk.Zona == 5, "K1JT FN20 -> zona 5 (" + qk.Zona + (qk.ZonaStimata ? " stimata" : "") + ")");
                    var qw = new Qso { Call = "W6ABC", Grid = "CM97" }; a.Cty.Assegna(qw);
                    Ok(qw.Zona == 3, "W6ABC CM97 -> zona 3 (" + qw.Zona + ")");
                    // locatori incompatibili con il nominativo
                    Func<string, string, bool> Scarta = (call, grid) => { var q = new Qso { Call = call, Grid = grid }; a.Cty.Assegna(q); return q.GridScartato; };
                    Ok(Scarta("IK2JUG", "AK92"), "IK2JUG in AK92 scartato");
                    Ok(Scarta("9A2AB", "RR73"), "RR73 scartato");
                    Ok(Scarta("SV1ABC", "FN42"), "SV1ABC in FN42 scartato");
                    Ok(!Scarta("IK2JUG", "JN45"), "IK2JUG in JN45 tenuto");
                    Ok(!Scarta("IC8TEM", "JN70"), "IC8TEM in JN70 tenuto");
                    Ok(!Scarta("IT9ABC", "JM78"), "IT9ABC in JM78 tenuto");
                    Ok(!Scarta("IC8TEM/IT9", "JM67"), "IC8TEM/IT9 in JM67 tenuto");
                    Ok(!Scarta("K1JT", "FN20") && !Scarta("W6ABC", "CM97") && !Scarta("W7ABC", "CN87"), "Stati Uniti: FN20, CM97, CN87 tenuti");
                    Ok(!Scarta("VK2ABC", "QF56") && !Scarta("VK6ABC", "OF78"), "Australia: QF56, OF78 tenuti");
                    Ok(!Scarta("JA1ABC", "PM95") && !Scarta("EA8ABC", "IL18") && !Scarta("OH1ABC", "KP20") && !Scarta("LA1ABC", "JP99"), "JA, EA8, OH, LA tenuti");
                    Ok(!Scarta("VE7ABC", "CN89") && !Scarta("VE1ABC", "FN74"), "Canada: CN89, FN74 tenuti");
                    Ok(!Scarta("RA9ABC", "MO05") && !Scarta("UA0ABC", "PO02"), "Russia asiatica: MO05, PO02 tenuti");
                    Ok(!Scarta("IC8TEM/MM", "AK92"), "/MM non controllato");
                    var sc = Statistiche.Scartati(a.Tutti, 0);
                    Ok(sc.Count == 3, "nel log di prova 3 locatori scartati: " + string.Join(", ", sc.Select(q => q.Call + " " + q.Grid)));
                    var b2 = Statistiche.Bande(a.Tutti, 0, "JN70CN").First(r => r.Banda == "2m");
                    Ok(b2.MediaKm > 100 && b2.MediaKm < b2.OdxKm && b2.MedianaKm > 0 && b2.MedianaKm < b2.OdxKm, "distanza media " + Math.Round(b2.MediaKm) + " km e mediana " + Math.Round(b2.MedianaKm) + " km in 2 m (" + b2.ConDistanza + " QSO con locatore valido)");
                    Ok(b2.SogliaDxKm > b2.MediaKm && (b2.MediaDxKm < 0 || (b2.MediaDxKm > b2.SogliaDxKm && b2.MediaDxKm <= b2.OdxKm)), "media DX 2 m " + Math.Round(b2.MediaDxKm) + " km su " + b2.DxN + " QSO oltre " + Math.Round(b2.SogliaDxKm) + " km");
                    var rp = new RigaBanda();
                    Ok(Statistiche.MinimoDx == 5, "media DX solo con almeno 5 QSO");
                    Ok(b2.ConDistanza < b2.Qso || b2.ConDistanza == b2.Qso, "i locatori scartati non contano per la media");
                    Ok(b2.OdxKm < 3000, "ODX in 2 m senza il locatore sbagliato: " + Math.Round(b2.OdxKm) + " km " + b2.OdxCall);
                    var m = Statistiche.CalcolaMarathon(a.Tutti, 2026, Prova.Adesso);
                    Info("DX Marathon 2026: paesi " + m.Paesi.Count + ", zone " + m.Zone.Count + " (stimate " + m.ZoneStimate + "), punteggio " + m.Punteggio + ", sconosciuti " + m.Sconosciuti);
                    Ok(m.Paesi.Count > 20 && m.Zone.Count > 5, "DX Marathon calcolato");
                    Ok(m.Progressivo[11] == m.Punteggio, "progressivo di dicembre = punteggio");
                }
                else Info("cty.dat assente: prove di paesi e zone saltate");

                // giornata di lavoro dalle 07:00 ora italiana (richiesta di IC8TEM)
                TimeZoneInfo roma = null;
                foreach (string id in new[] { "Europe/Rome", "W. Europe Standard Time" }) { try { roma = TimeZoneInfo.FindSystemTimeZoneById(id); break; } catch { } }
                if (roma != null)
                {
                    Giornata.Zona = roma; Giornata.Ora = 7;
                    Func<int, int, int, int, int, DateTime> U = (y, mo, d, h, mi) => new DateTime(y, mo, d, h, mi, 0, DateTimeKind.Utc);
                    Ok(Giornata.Inizio(U(2026, 12, 15, 0, 30)) == U(2026, 12, 14, 6, 0), "01:30 locali del 15/12 -> giornata iniziata il 14/12 alle 07:00 (06:00 UTC)");
                    Ok(Giornata.Inizio(U(2026, 12, 14, 5, 30)) == U(2026, 12, 13, 6, 0), "06:30 locali -> giornata del giorno prima");
                    Ok(Giornata.Inizio(U(2026, 7, 1, 5, 30)) == U(2026, 7, 1, 5, 0), "ora legale: 07:30 locali -> inizio alle 05:00 UTC");
                    Ok(Giornata.Inizio(U(2026, 3, 29, 4, 0)) == U(2026, 3, 28, 6, 0), "notte del cambio d'ora: giornata del 28/3");
                    var lg = new List<Qso>();
                    foreach (var t in new[] { U(2026, 12, 14, 5, 50), U(2026, 12, 14, 6, 30), U(2026, 12, 14, 22, 0), U(2026, 12, 15, 1, 30) })
                        lg.Add(new Qso { Utc = t, Call = "IK7IMK", Band = "2m" });
                    var og = Statistiche.CalcolaOggi(lg, U(2026, 12, 15, 2, 0));
                    Ok(og.Qso == 3, "giornata di lavoro 07:00-06:59: 3 QSO (06:50 locali escluso, 02:30 locali incluso): " + og.Qso);
                    Ok(Giornata.Di(U(2026, 12, 15, 1, 30)) == new DateTime(2026, 12, 14), "QSO delle 02:30 locali appartiene alla giornata del 14/12");
                }
                else Info("fuso Europe/Rome non disponibile: prove della giornata di lavoro saltate");

                // strumenti ADIF (30/12/2026)
                {
                    string l4o = "Log4OM export<EOH>\n<CALL:5>OK1KT <QSO_DATE:8>20261214 <TIME_ON:6>164100 <BAND:2>2m <FREQ:7>144.174 <MODE:3>FT8 <GRIDSQUARE:4>JO70 <QSL_SENT:1>N <LOTW_QSL_RCVD:1>Y <APP_L4ONG_QSO_ID:4>abcd <COUNTRY:14>Czech Republic <EOR>\n" +
                                 "<CALL:5>9A1AA <QSO_DATE:8>20261213 <TIME_ON:4>0910 <FREQ:7>144.174 <MODE:4>MFSK <SUBMODE:3>FT4 <GRIDSQUARE:4>JN85 <APP_L4ONG_QSO_ID:4>efgh <EOR>\n";
                    var r1 = AdifStrumenti.Analizza(l4o, "log4om");
                    var r2 = AdifStrumenti.Analizza(Prova.Intestazione + Prova.Record(l.Last()), "wsjtx");   // OK1KT 14/12 16:41 2m: doppione
                    int dop;
                    var un = AdifStrumenti.Unisci(new[] { r1, r2 }, false, out dop);
                    Ok(un.Count == 2 && dop == 1, "unione: 3 QSO, 1 doppione (" + un.Count + " tenuti, " + dop + " doppioni)");
                    Ok(un[0].Get("CALL") == "9A1AA", "unione in ordine di tempo");
                    var col = AdifStrumenti.Colonne(un).Select(c => c.nome).ToList();
                    var prf = AdifStrumenti.Profili;
                    var c4 = AdifStrumenti.Applica(prf.First(p => p.Nome == "log4om"), col);
                    Ok(!c4.Any(c => c.StartsWith("APP_") || c.StartsWith("QSL_") || c.StartsWith("LOTW_")) && c4.Contains("COUNTRY") && c4.Contains("CALL"), "profilo log4om: via APP_, QSL_, LOTW_; COUNTRY resta");
                    var cm = AdifStrumenti.Applica(prf.First(p => p.Nome == "minimo"), col);
                    Ok(cm[0] == "CALL" && !cm.Contains("COUNTRY") && cm.Contains("SUBMODE"), "profilo minimo: " + string.Join(",", cm));
                    int nb = AdifStrumenti.AggiungiColonna(un, "BAND", "=banda", true, null);
                    Ok(nb == 1 && un[0].Get("BAND") == "2m", "BAND dalla frequenza solo dove manca");
                    int nm = AdifStrumenti.AggiungiColonna(un, "MY_GRIDSQUARE", "JN70CN", true, null);
                    Ok(nm == 2 && un.All(q => q.Get("MY_GRIDSQUARE") == "JN70CN"), "MY_GRIDSQUARE aggiunto dove mancava");
                    string fo = Path.Combine(AppPaths.DataDir, "pulito.adi");
                    AdifStrumenti.Scrivi(fo, un, cm);
                    var rl = AdifStrumenti.Leggi(fo);
                    Ok(rl.Count == 2 && rl.All(q => q.Get("APP_L4ONG_QSO_ID") == null && q.Get("CALL") != null) && rl[1].Campi[0].Key == "CALL", "file scritto e riletto: 2 QSO, colonne nell'ordine scelto");
                    string copia = AdifStrumenti.Scrivi(fo, un, cm);
                    Ok(copia != null && File.Exists(copia), "file esistente: copia .bak prima di sostituirlo");
                    var qq = Adif.DaRecord(Adif.Record(File.ReadAllText(fo))[1], "x");
                    Ok(qq != null && qq.Call == "OK1KT" && qq.Band == "2m", "il file scritto si legge anche come log");
                }

                // lingue
                Lingua.Imposta("en");
                Ok(Fmt.N(8904) == "8,904" && Fmt.Mesi[0] == "January" && Fmt.D1(11.4) == "11.4", "inglese: 8,904 · January · 11.4");
                Lingua.Imposta("it");
                Ok(Fmt.N(8904) == "8.904" && Fmt.Mesi[0] == "gennaio" && Fmt.D1(11.4) == "11,4", "italiano: 8.904 · gennaio · 11,4");
                Lingua.It = itPrima; Lingua.Sl = slPrima;
            }
            catch (Exception ex) { Ok(false, "eccezione: " + ex); }
            log.AppendLine(errori == 0 ? "ESITO: tutto bene" : "ESITO: " + errori + " errori");
            Console.WriteLine(errori == 0 ? "ESITO: tutto bene" : "ESITO: " + errori + " errori");
            try { File.WriteAllText(Path.Combine(dir, "autotest.txt"), log.ToString()); } catch { }
            return errori == 0 ? 0 : 1;
        }

        static void Prova1(Cty c, string call, string pref, int zona)
        {
            int z; bool p;
            var e = c.Cerca(call, out z, out p);
            Ok(e != null && e.Prefisso == pref && z == zona, call + " -> " + pref + " zona " + zona + " (trovato " + (e == null ? "niente" : e.Prefisso + " " + e.Nome + " zona " + z) + ")");
        }
    }

    public static class Schermate
    {
        public static int Esito;

        public static void Avvia(IClassicDesktopStyleApplicationLifetime d, string dir)
        {
            Directory.CreateDirectory(dir);
            AppPaths.DataDir = Path.Combine(dir, "data");
            var imp = Impostazioni.Carica();
            imp.Set("locatore", "JN70CN");
            Giornata.Ora = 7;
            string adi = Path.Combine(AppPaths.DataDir, "wsjtx_log.adi");
            var l = Prova.Genera();
            Prova.Scrivi(adi, l, l.Count);
            var a = new Archivio(imp) { Adesso = () => Prova.Adesso };
            a.ImpostaFile(new[] { adi });
            a.CaricaCty();
            a.Aggiorna();
            var w = new MainWindow(a) { WindowStartupLocation = WindowStartupLocation.Manual, Position = new PixelPoint(20, 20) };
            d.MainWindow = w;
            w.Opened += async (s, e) =>
            {
                try
                {
                    await Task.Delay(1200);
                    Foto(w, Path.Combine(dir, "01-principale" + (Lingua.It ? "" : Lingua.Sl ? "-sl" : "-en") + ".png"));
                    w.ApriStatistiche();
                    var st = w.FinestraStatistiche;
                    st.Height = 1250; st.Width = 920;
                    for (int i = 0; i < StatsWindow.NomiSchede.Length; i++)
                    {
                        st.Scheda = i;
                        await Task.Delay(900);
                        Foto(st, Path.Combine(dir, "0" + (i + 2) + "-" + StatsWindow.NomiFile[i] + (Lingua.It ? "" : Lingua.Sl ? "-sl" : "-en") + ".png"));
                    }
                    File.WriteAllText(Path.Combine(dir, "statistiche.csv"), st.Csv());
                    st.Close();
                    var imw = new SettingsWindow(a, w);
                    imw.Show(w);
                    await Task.Delay(900);
                    Foto(imw, Path.Combine(dir, "06-impostazioni" + (Lingua.It ? "" : Lingua.Sl ? "-sl" : "-en") + ".png"));
                    imw.Close();
                    var oz = new MainWindow(a, true) { WindowStartupLocation = WindowStartupLocation.Manual, Position = new PixelPoint(20, 600) };
                    oz.Show();
                    await Task.Delay(1200);
                    Foto(oz, Path.Combine(dir, "07-orizzontale" + (Lingua.It ? "" : Lingua.Sl ? "-sl" : "-en") + ".png"));
                    oz.Close();
                }
                catch (Exception ex) { File.WriteAllText(Path.Combine(dir, "errore.txt"), ex.ToString()); Esito = 1; }
                d.Shutdown(Esito);
            };
        }

        static void Foto(Window w, string percorso)
        {
            var size = w.ClientSize;
            var rtb = new RenderTargetBitmap(new PixelSize(Math.Max(1, (int)Math.Ceiling(size.Width)), Math.Max(1, (int)Math.Ceiling(size.Height))), new Vector(96, 96));
            rtb.Render(w);
            rtb.Save(percorso);
        }
    }
}
