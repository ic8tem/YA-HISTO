#!/usr/bin/env python3
# YA-HISTO - log di prova "alla Log4OM" con tutte le colonne, per provare gli strumenti ADIF su file grandi (30/12/2026).
# Uso: genera_log4om.py <numero di QSO> <file.adi>
import random, sys
from datetime import datetime, timedelta

n = int(sys.argv[1]); out = sys.argv[2]
rnd = random.Random(126)
pref = [("I", "Italy", 15, 28, "EU", 248, ["JN61","JN70","JN71","JN45"]), ("DL", "Fed. Rep. of Germany", 14, 28, "EU", 230, ["JO31","JN48"]),
        ("OK", "Czech Republic", 15, 28, "EU", 503, ["JO70","JN79"]), ("9A", "Croatia", 15, 28, "EU", 497, ["JN75","JN85"]),
        ("K", "United States", 5, 8, "NA", 291, ["FN42","EM79","DM79"]), ("JA", "Japan", 25, 45, "AS", 339, ["PM95","QM05"]),
        ("PY", "Brazil", 11, 15, "SA", 108, ["GG66","GG87"]), ("VK", "Australia", 30, 59, "OC", 150, ["QF56","QG62"]),
        ("ZS", "South Africa", 38, 57, "AF", 462, ["KG33","KF05"]), ("G", "England", 14, 27, "EU", 223, ["IO91","IO83"])]
bande = [("160m",1.840),("80m",3.573),("40m",7.074),("30m",10.136),("20m",14.074),("17m",18.100),("15m",21.074),("12m",24.915),("10m",28.074),("6m",50.313),("2m",144.174)]
modi = [("FT8",None),("MFSK","FT4"),("CW",None),("SSB","USB"),("RTTY",None),("JT65",None),("MFSK","Q65")]
L = lambda: "".join(rnd.choice("ABCDEFGHIJKLMNOPQRSTUVWXYZ") for _ in range(rnd.randint(2,3)))
def f(k, v):
    v = str(v); return "<%s:%d>%s " % (k, len(v), v)
t0 = datetime(2005, 1, 1)
with open(out, "w", encoding="ascii", newline="\n") as fo:
    fo.write("ADIF Export from Log4OM 2\n" + f("ADIF_VER", "3.1.4") + f("PROGRAMID", "Log4OM") + f("PROGRAMVERSION", "2.27.0.0") + f("CREATED_TIMESTAMP", "20261230 080000") + "<EOH>\n")
    for i in range(n):
        p = rnd.choice(pref); b, fr = rnd.choice(bande); m, sm = rnd.choice(modi)
        t = t0 + timedelta(minutes=i * 85 + rnd.randint(0, 40))
        call = p[0] + str(rnd.randint(1, 9)) + L()
        g = rnd.choice(p[6]) + rnd.choice("ABCDEFGHIJKLMNOPQRSTUVWX").lower() + rnd.choice("abcdefghijklmnopqrstuvwx")
        r = [f("CALL", call), f("QSO_DATE", t.strftime("%Y%m%d")), f("TIME_ON", t.strftime("%H%M%S")), f("QSO_DATE_OFF", t.strftime("%Y%m%d")),
             f("TIME_OFF", (t + timedelta(minutes=1)).strftime("%H%M%S")), f("BAND", b), f("BAND_RX", b), f("FREQ", "%.6f" % (fr + rnd.random() / 1000)),
             f("FREQ_RX", "%.6f" % fr), f("MODE", m)]
        if sm: r.append(f("SUBMODE", sm))
        r += [f("RST_SENT", "-%02d" % rnd.randint(1, 24)), f("RST_RCVD", "-%02d" % rnd.randint(1, 24)), f("GRIDSQUARE", g), f("NAME", rnd.choice(["Pavel","John","Mario","Hans","Ken","Ana"])),
              f("QTH", rnd.choice(["Praha","Roma","Berlin","Tokyo","Rio"])), f("COUNTRY", p[1]), f("DXCC", p[5]), f("CQZ", p[2]), f("ITUZ", p[3]), f("CONT", p[4]),
              f("LAT", "N050 05.000"), f("LON", "E014 25.000"), f("DISTANCE", rnd.randint(200, 18000)), f("ANT_AZ", rnd.randint(0, 359)), f("ANT_EL", 0), f("ANT_PATH", "S"),
              f("PROP_MODE", rnd.choice(["F2","ES","TR","EME"])), f("TX_PWR", rnd.choice([100, 500, 50])), f("RX_PWR", 0), f("PFX", p[0] + "1"),
              f("STATION_CALLSIGN", "IC8TEM"), f("OPERATOR", "IC8TEM"), f("OWNER_CALLSIGN", "IC8TEM"), f("MY_GRIDSQUARE", "JN70CN"), f("MY_CITY", "Capri"),
              f("MY_COUNTRY", "Italy"), f("MY_DXCC", 248), f("MY_CQ_ZONE", 15), f("MY_ITU_ZONE", 28), f("MY_LAT", "N040 33.000"), f("MY_LON", "E014 14.000"),
              f("MY_RIG", "Elecraft K3"), f("MY_ANTENNA", "10 el DJ9BV"), f("MY_STATE", "NA"), f("MY_CNTY", "Napoli"), f("MY_POSTAL_CODE", "80073"),
              f("MY_STREET", "Via Prova 1"), f("MY_NAME", "Costantino"), f("RIG", "TS-590"), f("EMAIL", "op@example.com"), f("WEB", "https://qrz.com/db/" + call),
              f("ADDRESS", "Somewhere 12, City"), f("STATE", "XX"), f("CNTY", "Some County"), f("IOTA", ""), f("SOTA_REF", ""), f("POTA_REF", ""), f("WWFF_REF", ""),
              f("COMMENT", rnd.choice(["tnx", "73", "tropo", "nice sig", ""])), f("NOTES", "imported"), f("QSLMSG", "TNX QSO 73"), f("QSL_VIA", "BUREAU"),
              f("QSL_SENT", rnd.choice("NYR")), f("QSL_RCVD", rnd.choice("NYR")), f("QSL_SENT_VIA", "B"), f("QSL_RCVD_VIA", "B"), f("QSLSDATE", t.strftime("%Y%m%d")),
              f("QSLRDATE", t.strftime("%Y%m%d")), f("LOTW_QSL_SENT", "Y"), f("LOTW_QSL_RCVD", rnd.choice("NY")), f("LOTW_QSLSDATE", t.strftime("%Y%m%d")),
              f("LOTW_QSLRDATE", t.strftime("%Y%m%d")), f("EQSL_QSL_SENT", "Y"), f("EQSL_QSL_RCVD", rnd.choice("NY")), f("EQSL_QSLSDATE", t.strftime("%Y%m%d")),
              f("EQSL_QSLRDATE", t.strftime("%Y%m%d")), f("CLUBLOG_QSO_UPLOAD_STATUS", "Y"), f("CLUBLOG_QSO_UPLOAD_DATE", t.strftime("%Y%m%d")),
              f("QRZCOM_QSO_UPLOAD_STATUS", "Y"), f("QRZCOM_QSO_UPLOAD_DATE", t.strftime("%Y%m%d")), f("HRDLOG_QSO_UPLOAD_STATUS", "N"), f("HAMLOGEU_QSO_UPLOAD_STATUS", "N"),
              f("DCL_QSL_SENT", "N"), f("DCL_QSL_RCVD", "N"), f("SRX", rnd.randint(1, 999)), f("STX", i % 1000), f("CONTEST_ID", rnd.choice(["", "IARU-VHF", "CQ-WW-DX"])),
              f("CHECK", ""), f("CLASS", ""), f("ARRL_SECT", ""), f("AGE", rnd.randint(20, 80)), f("SFI", rnd.randint(70, 250)), f("K_INDEX", rnd.randint(0, 5)),
              f("A_INDEX", rnd.randint(1, 30)), f("MAX_BURSTS", ""), f("MS_SHOWER", ""), f("NR_BURSTS", ""), f("NR_PINGS", ""), f("SAT_NAME", ""), f("SAT_MODE", ""),
              f("SIG", ""), f("SIG_INFO", ""), f("SKCC", ""), f("TEN_TEN", ""), f("UKSMG", ""), f("USACA_COUNTIES", ""), f("VUCC_GRIDS", ""), f("FISTS", ""),
              f("CREDIT_SUBMITTED", "DXCC"), f("CREDIT_GRANTED", ""), f("AWARD_SUBMITTED", ""), f("AWARD_GRANTED", ""), f("GUEST_OP", ""), f("SWL", "N"),
              f("FORCE_INIT", "N"), f("PRECEDENCE", ""), f("REGION", ""), f("SILENT_KEY", "N"), f("SUBMODE_RX", ""), f("CONTACTED_OP", ""), f("EQ_CALL", ""),
              f("APP_L4ONG_QSO_ID", "%08x-%04x" % (rnd.getrandbits(32), i % 65536)), f("APP_L4ONG_SOAPBOX", ""), f("APP_L4ONG_QSO_CONFIRMATIONS", "[QSL:N][LOTW:Y][EQSL:N]"),
              f("APP_L4ONG_RX_PWR", ""), f("APP_L4ONG_CQZONE", p[2]), f("APP_L4ONG_IMPORTED", "1"), f("APP_L4ONG_AWARD_REFS", "DXCC|%d;WAZ|%d" % (p[5], p[2]))]
        fo.write("".join(r) + "<EOR>\n")
