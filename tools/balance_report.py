#!/usr/bin/env python3
"""Fotografia del bilanciamento: legge i CSV di tools/BalanceSim e li confronta con le curve obiettivo.

Uso:  python3 tools/balance_report.py bilanciamento/        (cartella con giorni.csv e partite.csv)
Scrive nella stessa cartella: rapporto.md (tabelle) e curve.png (grafici, mediana per stile + fascia obiettivo).
Le curve obiettivo sono quelle approvate nel documento di bilanciamento (giocatore Medio).
"""
import csv
import statistics
import sys
from collections import defaultdict
from pathlib import Path

CHECK_DAYS = [30, 90, 180, 365]
STYLES = ["Passivo", "Medio", "Aggressivo"]
COLORS = {"Passivo": "#257de0", "Medio": "#f47230", "Aggressivo": "#00b894"}

# metrica -> (titolo, {giorno: (min, max)}, stile a cui si applica l'obiettivo)
TARGETS = {
    "livello": ("Livello del warlock", {30: (3, 4), 90: (6, 7), 180: (9, 11), 365: (14, 16)}, "Medio"),
    "potere": ("Potere in cassa", {30: (20, 40), 90: (40, 80), 180: (60, 120), 365: (100, 200)}, "Medio"),
    "entrate_giorno": ("Entrate al giorno", {30: (3, 5), 90: (6, 10), 180: (10, 16), 365: (15, 25)}, "Medio"),
    # Ritmo alla Bannerlord (scelto dall'utente 2026-12-19): il primo anno è delle compagnie, le zone arrivano tardi.
    "grado": ("Grado di Rinomanza", {30: (0, 0), 90: (1, 1), 180: (1, 2), 365: (2, 3)}, "Medio"),
    "zone": ("Zone possedute", {30: (0, 0), 90: (0, 0), 180: (0, 1), 365: (1, 3)}, "Medio"),
    "sigilli_cum": ("Sigilli (tuoi, cumulativi)", {30: (0, 0), 90: (1, 1), 180: (2, 3), 365: (4, 5)}, "Medio"),
    "sigilli_rivale_cum": ("Sigilli del rivale (cumulativi)", {30: (0, 0), 90: (1, 1), 180: (2, 2), 365: (3, 5)}, "Medio"),
    "marchi": ("Marchi di corruzione", {30: (0, 1), 90: (1, 2), 180: (2, 4), 365: (3, 5)}, "Aggressivo"),
}


def load(folder):
    days = list(csv.DictReader(open(folder / "giorni.csv", encoding="utf-8")))
    games = list(csv.DictReader(open(folder / "partite.csv", encoding="utf-8")))
    return days, games


def series(days):
    """(stile, metrica) -> {giorno: [valori per seed]} per il giocatore, più le metriche del rivale."""
    out = defaultdict(lambda: defaultdict(list))
    by_game = defaultdict(list)
    for r in days:
        by_game[(r["seed"], r["stile"], r["lord"])].append(r)
    for (seed, style, lord), rows in by_game.items():
        rows.sort(key=lambda r: int(r["giorno"]))
        prev_day, prev_in = 0, 0
        cum, prev_s = 0, 0
        for r in rows:
            d = int(r["giorno"])
            income = int(r["entrate"])
            per_day = (income - prev_in) / max(1, d - prev_day)
            prev_day, prev_in = d, income
            s = int(r["sigilli"])
            cum += max(0, s - prev_s)  # un'Era chiusa o l'Oblio azzerano i Sigilli
            prev_s = s
            if lord == "giocatore":
                for k in ("livello", "potere", "zone", "marchi", "stress", "diffidenza", "dominio", "grado", "rinomanza"):
                    out[(style, k)][d].append(float(r[k]))
                out[(style, "entrate_giorno")][d].append(per_day)
                out[(style, "sigilli_cum")][d].append(cum)
            elif lord == "rivale":  # il rivale più avanti (rivale1..3 sono i singoli Lord)
                out[(style, "sigilli_rivale_cum")][d].append(cum)
                out[(style, "potere_rivale")][d].append(float(r["potere"]))
    return out


def median_at(s, style, metric, day):
    data = s.get((style, metric), {})
    if not data:
        return None
    d = min(data, key=lambda x: abs(x - day))
    return statistics.median(data[d])


def verdict(v, lo, hi):
    if v is None:
        return "?"
    if v < lo:
        return "BASSO"
    if v > hi:
        return "ALTO"
    return "ok"


def fmt(v):
    return "-" if v is None else (f"{v:.0f}" if abs(v) >= 10 else f"{v:.1f}")


def last_rows(days):
    last = {}
    for r in days:
        key = (r["seed"], r["stile"], r["lord"])
        if key not in last or int(r["giorno"]) > int(last[key]["giorno"]):
            last[key] = r
    return last


def report(folder, days, games, s):
    lines = [f"# Fotografia del bilanciamento ({folder.name})", ""]
    seeds = len({g["seed"] for g in games})
    n_days = max(int(g["giorni"]) for g in games)
    lines += [f"{len(games)} partite simulate ({seeds} semi x {len({g['stile'] for g in games})} stili), {n_days} giorni ciascuna. Valori = mediana.", ""]

    lines += ["## Curve obiettivo", "", "| Metrica | Stile | " + " | ".join(f"Giorno {d}" for d in CHECK_DAYS) + " |",
              "|---|---|" + "---|" * len(CHECK_DAYS)]
    for key, (title, tgt, style) in TARGETS.items():
        cells = []
        for d in CHECK_DAYS:
            if d > n_days:
                cells.append("-")
                continue
            v = median_at(s, style, key, d)
            lo, hi = tgt[d]
            cells.append(f"{fmt(v)} ({lo}-{hi}) **{verdict(v, lo, hi)}**")
        lines.append(f"| {title} | {style} | " + " | ".join(cells) + " |")
    lines.append("")

    # Potere in cassa rispetto alle entrate: regola "massimo circa 10 giorni di entrate".
    lines += ["## Potere fermo in cassa (regola: non più di circa 10 giorni di entrate)", "", "| Stile | " + " | ".join(f"Giorno {d}" for d in CHECK_DAYS) + " |",
              "|---|" + "---|" * len(CHECK_DAYS)]
    for style in STYLES:
        cells = []
        for d in CHECK_DAYS:
            p, inc = median_at(s, style, "potere", d), median_at(s, style, "entrate_giorno", d)
            cells.append("-" if p is None or not inc else f"{p / inc:.0f} giorni")
        lines.append(f"| {style} | " + " | ".join(cells) + " |")
    lines.append("")

    # Chi vince l'Era.
    lines += ["## Il rivale vince? (obiettivo: sotto il 30% contro il Medio, sopra il 70% contro il Passivo)", "",
              "| Stile | Era chiusa dal rivale | Era chiusa da te | Più Sigilli del rivale | Partite |", "|---|---|---|---|---|"]
    for style in STYLES:
        g = [x for x in games if x["stile"] == style]
        if not g:
            continue
        lost = sum(int(x["ere_perse"]) > 0 for x in g)
        won = sum(int(x["ere_vinte"]) > 0 for x in g)
        behind = sum(int(x["sigilli_rivale"]) > int(x["sigilli"]) for x in g)
        lines.append(f"| {style} | {100 * lost / len(g):.0f}% | {100 * won / len(g):.0f}% | {100 * behind / len(g):.0f}% | {len(g)} |")
    lines.append("")

    # Da dove viene e dove va il Potere (totale a fine partita).
    last = last_rows(days)
    for who in ("giocatore", "rivale"):
        lines += [f"## Potere del {who}: entrate e uscite a fine partita (quota sul totale, mediana delle partite)", ""]
        in_cols = [c for c in days[0] if c.startswith("in_")]
        out_cols = [c for c in days[0] if c.startswith("out_")]
        lines += ["| Stile | Entrate totali | Voci principali (entrate) | Uscite totali | Voci principali (uscite) | Uscite sotto il 5% |", "|---|---|---|---|---|---|"]
        for style in STYLES:
            rows = [r for k, r in last.items() if k[1] == style and k[2] == who]
            if not rows:
                continue
            tot_in = statistics.median(int(r["entrate"]) for r in rows)
            tot_out = statistics.median(int(r["uscite"]) for r in rows)
            sum_in = {c: sum(int(r[c]) for r in rows) for c in in_cols}
            sum_out = {c: sum(int(r[c]) for r in rows) for c in out_cols}
            all_in, all_out = sum(sum_in.values()) or 1, sum(sum_out.values()) or 1
            top_in = ", ".join(f"{c[3:]} {100 * v / all_in:.0f}%" for c, v in sorted(sum_in.items(), key=lambda x: -x[1]) if v > 0 and v / all_in >= 0.02)
            top_out = ", ".join(f"{c[4:]} {100 * v / all_out:.0f}%" for c, v in sorted(sum_out.items(), key=lambda x: -x[1]) if v > 0 and v / all_out >= 0.02)
            small = ", ".join(c[4:] for c, v in sum_out.items() if v / all_out < 0.05 and c not in ("out_altro", "out_benedizioni_vecchie", "out_negozio_reliquie"))
            lines.append(f"| {style} | {tot_in:.0f} | {top_in or '-'} | {tot_out:.0f} | {top_out or '-'} | {small or '-'} |")
        lines.append("")

    # Riepilogo partite.
    lines += ["## Partite (mediana; giorno -1 = mai)", "", "| Stile | Primo Sigillo | Prima conquista | Primo marchio | Zone tue | Zone rivale | Morti | Ordini imposti | Rifiuti | Livello finale |",
              "|---|---|---|---|---|---|---|---|---|---|"]
    for style in STYLES:
        g = [x for x in games if x["stile"] == style]
        if not g:
            continue

        def med(k, never_ok=False):
            vals = [int(x[k]) for x in g]
            hit = [v for v in vals if v >= 0]
            pct = 100 * len(hit) / len(vals)
            if never_ok:
                return f"{statistics.median(hit):.0f} ({pct:.0f}% delle partite)" if hit else "mai"
            return f"{statistics.median(vals):.0f}"

        lines.append(f"| {style} | {med('primo_sigillo', True)} | {med('prima_conquista', True)} | {med('primo_marchio', True)} | {med('zone')} | {med('zone_rivale')} | "
                     f"{med('morti')} | {med('ordini')} | {med('rifiuti')} | {med('livello')} |")
    lines.append("")
    (folder / "rapporto.md").write_text("\n".join(lines), encoding="utf-8")
    return "\n".join(lines)


def charts(folder, s):
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt

    metrics = list(TARGETS.items()) + [("potere_rivale", ("Potere in cassa del rivale", {}, None)), ("stress", ("Stress del warlock", {}, None))]
    fig, axes = plt.subplots(3, 3, figsize=(15, 12), dpi=110)
    fig.patch.set_facecolor("#ffffff")
    for ax, (key, (title, tgt, tstyle)) in zip(axes.flat, metrics):
        for style in STYLES:
            data = s.get((style, key))
            if not data:
                continue
            xs = sorted(data)
            ys = [statistics.median(data[x]) for x in xs]
            ax.plot(xs, ys, color=COLORS[style], lw=2, label=style)
        if tgt:
            ds = sorted(tgt)
            ax.fill_between(ds, [tgt[d][0] for d in ds], [tgt[d][1] for d in ds], color="#191919", alpha=0.10, lw=0,
                            label=f"obiettivo ({tstyle})")
        ax.set_title(title, fontsize=11, color="#191919", loc="left")
        ax.grid(color="#e6e6e6", lw=0.8)
        ax.set_axisbelow(True)
        for sp in ("top", "right"):
            ax.spines[sp].set_visible(False)
        for sp in ("left", "bottom"):
            ax.spines[sp].set_color("#bdbdbd")
        ax.tick_params(colors="#666666", labelsize=8)
        ax.set_xlabel("giorno", fontsize=8, color="#666666")
        ax.margins(x=0.03)
    handles, labels = axes.flat[0].get_legend_handles_labels()
    fig.suptitle("Mediana per stile di gioco; fascia grigia = curva obiettivo", y=0.995, fontsize=13, color="#191919")
    fig.legend(handles, labels, loc="upper center", bbox_to_anchor=(0.5, 0.97), ncol=4, frameon=False, fontsize=10)
    fig.tight_layout(rect=(0, 0, 1, 0.94))
    fig.savefig(folder / "curve.png")


def main():
    folder = Path(sys.argv[1] if len(sys.argv) > 1 else "bilanciamento")
    days, games = load(folder)
    s = series(days)
    print(report(folder, days, games, s))
    try:
        charts(folder, s)
        print(f"\ngrafici: {folder / 'curve.png'}")
    except ImportError:
        print("\n(matplotlib non installato: niente grafici)")


if __name__ == "__main__":
    main()
