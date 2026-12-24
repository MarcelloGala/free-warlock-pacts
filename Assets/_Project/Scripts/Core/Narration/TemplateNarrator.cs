using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using FreeWarlockPacts.Core.Events;
using FreeWarlockPacts.Core.Util;

namespace FreeWarlockPacts.Core.Narration
{
    /// <summary>Narratore offline a template. Sempre disponibile, è anche il ripiego dell'LLM.</summary>
    public sealed class TemplateNarrator : INarrator
    {
        private readonly IRandom _random;

        public TemplateNarrator(IRandom random) => _random = random;

        public static readonly Dictionary<string, string[]> Templates = new Dictionary<string, string[]>
        {
            ["arrivo"] = new[] { "{A}, {c} che {q}, arriva a {R} in cerca di fortuna.", "Nuova faccia a {R}: {A}. Dicono che {q}." },
            ["partenza"] = new[] { "{P} partono verso {R} per {K}.", "Compagnia improbabile: {P}. Direzione {R}, per {K}." },
            ["supplica"] = new[] { "{A} cade davanti a {M} e invoca il tuo nome.", "Col sangue in bocca, {A} sussurra il patto. Ha bisogno di te." },
            ["grazia"] = new[] { "Una voce antica risponde. {A} si rialza con gli occhi pieni di fuoco.", "Il patto brucia nelle vene di {A}, che torna in piedi ridendo." },
            ["abbandono"] = new[] { "Nessuno risponde. {A} muore a {R} chiedendosi perché.", "Il silenzio è la tua risposta. {A} smette di pregare, e di respirare." },
            ["morte"] = new[] { "{A} cade a {R}, abbattuto da {M}. Livello {L}, molti rimpianti.", "La storia di {A} finisce a {R}. {M} non saprà mai che {q}." },
            ["sterminio"] = new[] { "Della compagnia partita per {R} non resta nessuno in piedi.", "A {R} restano solo armi spezzate." },
            ["rifiuto"] = new[] { "Gli imponi {K}. {A} ti guarda storto: «{B}»", "{A} riceve l'ordine ({K}) e lo rimanda al mittente: «{B}»" },
            ["sfida"] = new[] { "{A} accetta la sfida di {K}: «{B}»", "Ordine ricevuto. {A} parte per {K}. «{B}»" },
            ["marchio"] = new[] { "La punizione arriva di notte. {A}: {X}", "{A} si sveglia diverso. {X}" },
            ["perdono"] = new[] { "Hai perdonato {A}. Il silenzio dopo pesa più di una punizione.", "Niente punizione per {A}, stavolta. Se ne ricorderà." },
            ["reliquia"] = new[] { "{P} tornano da {R} con {K}. Il tuo Altare ha una cosa in più.", "{K} è stata presa a {R}. {A} la tiene lontana dagli occhi, per sicurezza." },
            ["vittoria"] = new[] { "{P} tornano da {R} vittoriosi.{T}", "Missione compiuta a {R}. {A} racconta la storia, gonfiandola parecchio.{T}" },
            ["livello"] = new[] { "{A} sale al livello {L}. Continua a {q}, ma con più convinzione.", "{A} è più forte (livello {L}). Le leggende cominciano così." },
            ["offerta"] = new[] { "Nel sonno, {A} sente una voce che offre un patto. Al risveglio, accetta.", "{A} firma col proprio sangue. Ora è di {W}, almeno un po'." },
            ["revoca"] = new[] { "Il potere abbandona {A} come un mantello strappato. Non dimenticherà.", "Ritiri la mano. {A} si sente più leggero, e molto più arrabbiato." },
            ["apostasia"] = new[] { "{A} brucia il sigillo del patto e si inginocchia davanti a {W}.", "{A} rinnega il patto davanti a tutti. Ora serve {W}." },
            ["dominio"] = new[] { "{A} pianta il suo stendardo a {R} e se ne proclama signore.", "{R} ha un nuovo padrone: {A}." },
            ["caduta"] = new[] { "{R} cade sotto l'ombra. Le strade non sono più sicure.", "Le campane di {R} tacciono." },
            ["liberazione"] = new[] { "{P} liberano {R}. Le campane tornano a suonare.", "{R} è di nuovo libera, grazie a {P}." },
            ["benedizione"] = new[] { "Il tuo sguardo si posa su {A}: {K}." },
            ["evocazione"] = new[] { "Dal nulla, la tua voce chiama {A}, {c} che {q}. Risponde subito." },
            ["preghiera"] = new[] { "{A} prega a {R}. La candela è accesa sull'Altare.", "Una nuova preghiera sale da {R}: è {A}." },
            ["risposta"] = new[] { "Hai risposto a {A}: {K}." },
            ["patrono"] = new[] { "Come suo patrono, doni a {A}: {K}.", "Il patto si fa più profondo: {A} riceve {K}." },
            ["sigillo"] = new[] { "{W} chiude un Sigillo a {R}: {K}.", "A {R} qualcosa si spezza per sempre. {W} ha il suo Sigillo: {K}." },
            ["rito"] = new[] { "{W} ha cinque Sigilli. Il Rito Finale comincia a {R}.", "Il cielo su {R} si apre: {W} celebra il Rito Finale." },
            ["era"] = new[] { "Si chiude un'Era. {W} ha vinto, e il mondo non sarà più lo stesso.", "Una nuova Era comincia sotto il segno di {W}." },
            ["oblio"] = new[] { "{W} sprofonda nell'Oblio. Tornerà, più debole.", "Di {W} resta solo un'eco. Per ora." },
            ["ritorno"] = new[] { "{W} riemerge dall'Oblio, con una cicatrice in più.", "Nessuno è morto davvero: {W} è tornato." },
            ["cacciatori"] = new[] { "{W} sguinzaglia i suoi Cacciatori contro {K}.", "Cacciatori di {W} si mettono in marcia: cercano {K}." },
            ["alleanza"] = new[] { "Patto tra Lord: {W} e {K} si alleano, per ora.", "Due Lord si stringono la mano nell'ombra: {W} e {K}." },
            ["incrocio"] = new[] { "{P} si fronteggiano a {R}. Nessuno si muove.", "A {R} due compagnie si fissano. Basta una parola." },
            ["scontro"] = new[] { "A {R} lo scontro tra Lord si chiude: {K}.", "Sangue a {R}: {K}." },
            ["tentazione"] = new[] { "Un'ombra di {W} sussurra all'orecchio di {A}.", "{A} riceve un'offerta da {W}. Ci sta pensando." },
            ["ascensione"] = new[] { "{A} ascende: {K}.", "La storia di {A} si chiude in alto: {K}." },
            ["benedizione_lord"] = new[] { "{W} sceglie un nuovo dono per sé: {K}.", "Qualcosa cambia nel profondo di {W}: {K}." },
            ["notabile"] = new[] { "A {R} {K} accetta il patto con {W}. Nessuno se ne accorge, per ora.", "{K} di {R} firma con {W}: da domani lavora per te senza muoversi di casa." },
            ["deposto"] = new[] { "A {R} {K} viene deposto: il patto con {W} è finito.", "Cade {K} di {R}, e con lui il patto con {W}." },
            ["grado"] = new[] { "Il nome di {W} corre di bocca in bocca: {K}.", "Nelle taverne ora si parla di {W} ({K})." },
            ["rivolta"] = new[] { "{R} smette di obbedire a {W}: {K}.", "A {R} i soldati di {W} gettano le armi: {K}." },
            ["avamposto"] = new[] { "{W} rinforza {R}: mura nuove, più difensori ({K}).", "A {R} si alzano altre mura nel nome di {W} ({K})." },
            ["velo"] = new[] { "Il Rito si difende: {A} e i suoi Cacciatori si perdono nella nebbia.", "Una nebbia senza fine inghiotte i Cacciatori di {A}." },
            ["conquista"] = new[] { "{R} ora appartiene a {W}: {K}.", "Sulle mura di {R} sventola il segno di {W} ({K})." },
            ["agguato"] = new[] { "Dal nulla, {M} piombano su {P}. È opera di {W}.", "{P} cadono in un agguato: {M}, mandati da {W}." },
            ["amore"] = new[] { "Tra {P} c'è qualcosa, ormai lo sanno tutti tranne loro.", "{P}: al bivacco si siedono sempre più vicini." },
            ["abbandona"] = new[] { "{A} lascia la compagnia nella notte, senza salutare.", "Una lite di troppo: {A} se ne va per la sua strada." },
            ["scorta"] = new[] { "{K} si mette al seguito di {A}. Mangia molto, chiede poco.", "Da oggi {A} non viaggia più solo: {K} gli cammina dietro." },
            ["eclissi"] = new[] { "A mezzogiorno il sole si spegne su {R}. Le sentinelle non vedono più le mura: è {W}.", "{W} stende la notte su {R}. Per giorni nessuno saprà difenderla." },
            ["sogno"] = new[] { "Tutto il regno attorno a {R} sogna la stessa cosa, la stessa notte: {W}.", "Al risveglio, la gente vicino a {R} ripete un nome che non conosceva: {W}." },
            ["profezia"] = new[] { "Un veggente di {W} parla nel sonno: {K}.", "{W} ascolta la profezia di un pazzo: {K}." },
            ["carestia"] = new[] { "{W} soffia sui campi di {K}: il grano marcisce in una notte.", "Le terre di {K} smettono di dare frutti. Qualcuno sorride: {W}." },
            ["crociata"] = new[] { "Il vescovo di {R} parla dal pulpito contro {K}: le guarnigioni si svuotano. Ringrazia {W}.", "Da {R} parte una crociata contro {K}, benedetta da un vescovo che prega {W}." },
            ["coalizione"] = new[] { "I regni hanno paura di {W}: firmano un'alleanza contro di lui.", "Re che si odiavano siedono allo stesso tavolo. Il nemico comune è {W}." },
            ["coalizione_sciolta"] = new[] { "La paura di {W} si è affievolita: i regni sciolgono la coalizione.", "Ognuno torna ai suoi confini: {W} non fa più così paura." },
            ["crociata_respinta"] = new[] { "I crociati dei regni si spezzano sotto le mura di {R}. {W} ne esce più temuto.", "A {R} la crociata contro {W} finisce nel fango." },
            ["crociata_vinta"] = new[] { "I crociati dei regni entrano a {R}: {W} perde la zona.", "Le campane suonano a {R}: i regni l'hanno strappata a {W}." },
            ["scorta_persa"] = new[] { "Il Potere non basta più: {K} lascia {A} e torna nel suo mondo.", "Niente paga, niente scorta. {K} abbandona {A}." },
            ["guardia"] = new[] { "{W} lascia {K} di guardia a {R}. Chi passa, paga.", "A {R} ora veglia {K}, per conto di {W}." },
            ["influenza"] = new[] { "{K} si aggira per {R}. La gente comincia a pregare {W}, per paura o per fede.", "A {R} si sussurra il nome di {W}: è colpa di {K}." },
            ["assedio"] = new[] { "{A} pianta le tende sotto {R}. L'assedio comincia.", "{R} chiude le porte: {A} la stringe d'assedio per {W}." },
            ["assalto_fallito"] = new[] { "L'assedio di {R} fallisce. {A} si ritira coperto di lividi.", "Le mura di {R} reggono. {W} dovrà riprovarci." },
            ["consegna"] = new[] { "{A} consegna {K} a {R}. {W} ne è soddisfatto, a modo suo.", "{K} è arrivata a {R}: ora è di {W} per sempre." },
            ["custodia"] = new[] { "{K} riposa ora a {R}, custodita per {W}.", "{A} nasconde {K} tra le pietre di {R}." },
            ["reliquia_persa"] = new[] { "Con {A} se ne va anche {K}: la reliquia torna dov'era.", "{K} scivola via dalle mani di {A} e torna al suo posto." },
            ["reliquia_scomparsa"] = new[] { "{A} svanisce nell'ombra, e {K} con lui. Per ora se ne perdono le tracce.", "{K} sparisce insieme a {A}. Prima o poi riapparirà." },
            ["reliquia_tornata"] = new[] { "{K} è ricomparsa a {R}. Qualcuno dovrà andare a riprenderla.", "A {R} si torna a parlare di {K}: è di nuovo lì." },
            ["reliquia_rubata"] = new[] { "Presa {R}, {W} si porta via anche {K}.", "{K} cambia padrone: ora è di {W}." },
            ["ordine"] = new[] { "Ordini a {A}: {K}.", "{A} lascia tutto per obbedirti: {K}." },
            ["complotto"] = new[] { "{A} ha scoperto un complotto: {W} {K}, {Z}.", "Origliando nel posto sbagliato, {A} scopre che {W} {K}, {Z}." },
            ["trama_fallita"] = new[] { "Il complotto di {W} va a vuoto: {Y}.", "{W} rinuncia, per ora: {Y}." },
            ["indagine_vuota"] = new[] { "{P} frugano {R} da cima a fondo. Niente: nessuno trama qui, o lo fa molto bene.", "A {R} solo chiacchiere da taverna. {P} tornano a mani vuote." },
            ["furto"] = new[] { "{A} strappa {K} ai vinti. Ora è di {W}.", "{K} cambia padrone: se la prende {A}, per {W}." },
        };

        public static readonly Dictionary<string, EventTone> Tones = new Dictionary<string, EventTone>
        {
            ["morte"] = EventTone.Dark, ["sterminio"] = EventTone.Dark, ["apostasia"] = EventTone.Dark, ["caduta"] = EventTone.Dark,
            ["abbandono"] = EventTone.Dark, ["revoca"] = EventTone.Dark, ["supplica"] = EventTone.Dark, ["cacciatori"] = EventTone.Dark,
            ["oblio"] = EventTone.Dark, ["tentazione"] = EventTone.Dark, ["incrocio"] = EventTone.Dark,
            ["dominio"] = EventTone.Gold, ["grazia"] = EventTone.Gold, ["offerta"] = EventTone.Gold, ["benedizione"] = EventTone.Gold,
            ["evocazione"] = EventTone.Gold, ["sigillo"] = EventTone.Gold, ["rito"] = EventTone.Gold, ["ascensione"] = EventTone.Gold,
            ["preghiera"] = EventTone.Gold, ["era"] = EventTone.Gold, ["reliquia"] = EventTone.Gold,
            ["rifiuto"] = EventTone.Dark, ["marchio"] = EventTone.Dark,
            ["conquista"] = EventTone.Gold, ["avamposto"] = EventTone.Gold, ["notabile"] = EventTone.Gold, ["deposto"] = EventTone.Dark, ["rivolta"] = EventTone.Dark, ["grado"] = EventTone.Gold, ["scorta"] = EventTone.Gold, ["amore"] = EventTone.Gold, ["abbandona"] = EventTone.Dark, ["scorta_persa"] = EventTone.Dark, ["eclissi"] = EventTone.Dark, ["sogno"] = EventTone.Gold, ["profezia"] = EventTone.Gold, ["carestia"] = EventTone.Dark, ["crociata"] = EventTone.Dark, ["coalizione"] = EventTone.Dark, ["coalizione_sciolta"] = EventTone.Gold, ["crociata_respinta"] = EventTone.Gold, ["crociata_vinta"] = EventTone.Dark, ["velo"] = EventTone.Gold, ["consegna"] = EventTone.Gold, ["custodia"] = EventTone.Gold,
            ["agguato"] = EventTone.Dark, ["assalto_fallito"] = EventTone.Dark, ["reliquia_persa"] = EventTone.Dark, ["reliquia_scomparsa"] = EventTone.Dark, ["reliquia_tornata"] = EventTone.Gold, ["reliquia_rubata"] = EventTone.Dark,
            ["complotto"] = EventTone.Dark, ["furto"] = EventTone.Dark
        };

        private static readonly Regex Placeholder = new Regex(@"\{(\w+)\}");

        public static string Fill(string template, GameEvent e)
        {
            var hero = e.Heroes.FirstOrDefault() ?? new Dictionary<string, object>();
            string H(string key) => hero.TryGetValue(key, out var v) ? v?.ToString() ?? "" : "";
            var names = e.Heroes.Select(h => h.TryGetValue("nome", out var n) ? n?.ToString() : "?").ToList();
            var tribute = e.Get("tributo");

            return Placeholder.Replace(template, m =>
            {
                switch (m.Groups[1].Value)
                {
                    case "A": return H("nome");
                    case "c": return H("classe").ToLowerInvariant();
                    case "q": return H("stranezza");
                    case "L": return H("livello");
                    case "W": return e.Get("lord") ?? H("patto");
                    case "P": return JoinNames(names);
                    case "R": return e.RegionName ?? "";
                    case "M": return e.Get("nemico") ?? "il destino";
                    case "K": return e.Get("missione") ?? e.Get("dettaglio") ?? "";
                    case "B": return e.Get("battuta") ?? "...";
                    case "Z": return e.Get("scopo") ?? "";
                    case "Y": return e.Get("motivo") ?? "";
                    case "X": return e.Get("marchio") ?? "";
                    case "T": return string.IsNullOrEmpty(tribute) || tribute == "0" ? "" : $" Ti offrono {tribute} di Potere.";
                    default: return "";
                }
            });
        }

        public static string JoinNames(IReadOnlyList<string> names) =>
            names.Count < 2 ? names.FirstOrDefault() ?? "" : string.Join(", ", names.Take(names.Count - 1)) + " e " + names.Last();

        public bool Generative => false;

        public Task<string> NarrateEventAsync(GameEvent e) => Task.FromResult(NarrateEvent(e));

        /// <summary>I template non aggiungono righe di colore: i testi del gioco bastano.</summary>
        public Task<string> DescribeAsync(Dictionary<string, object> packet) => Task.FromResult<string>(null);

        /// <summary>Le chiacchiere già scritte le sceglie il gioco (vedi <see cref="PhaseOne.Chatter"/>).</summary>
        public Task<string> ChatAsync(Dictionary<string, object> packet) => Task.FromResult<string>(null);

        public string NarrateEvent(GameEvent e)
        {
            var text = Templates.TryGetValue(e.Type, out var list) ? Fill(_random.Pick(list), e) : $"{e.Type}.";
            return text.Length > 0 ? char.ToUpperInvariant(text[0]) + text.Substring(1) : text;
        }

        public Task<string> NarratePrayerAsync(Dictionary<string, object> p) => Task.FromResult(NarratePrayer(p));

        public string NarratePrayer(Dictionary<string, object> p)
        {
            string S(string k) => p.TryGetValue(k, out var v) ? v?.ToString() ?? "" : "";
            var request = p.TryGetValue("richiesta", out var r) && r is Dictionary<string, object> rd && rd.TryGetValue("nome", out var n) ? n?.ToString() : null;
            var recent = p.TryGetValue("eventi_recenti", out var ev) && ev is IEnumerable<string> evs ? evs.LastOrDefault() : null;
            var opening = _random.Pick(new[] { "Mio Signore delle profondità", "Tu che ascolti nel buio", "Padrone mio", "Voce antica" });
            var why = string.IsNullOrEmpty(recent) ? "" : $" Hai visto cosa è successo: {recent}.";

            switch (S("tipo"))
            {
                case "supplica":
                    return $"{opening}, non lasciarmi qui!{why} Rialzami, e sarò tuo fino all'ultimo respiro.";
                case "tentazione":
                    return $"{opening}... un'altra voce mi parla, stanotte. Promette cose che tu non mi hai mai dato. Dimmi perché dovrei restare.";
                case "ascensione":
                    return $"{opening}, ho camminato abbastanza in mezzo ai mortali. Fammi diventare qualcosa di più.";
                case "crescita":
                    return S("scelta") == "Pacchetto del warlock"
                        ? $"{opening}, mi hai scelto tra tanti. Non so ancora cosa sono. Dimmi tu cosa devo diventare: io sogno {request ?? "il tuo potere"}."
                        : $"{opening}, sento il patto crescere dentro di me.{why} Insegnami qualcosa di nuovo: io vorrei {request ?? "un segno"}.";
                case "intercessione":
                    return $"{opening}, non chiedo per me. {S("compagno")} ha bisogno di te più di quanto sappia.";
                default:
                    return $"{opening},{why} Dammi {request ?? "un segno"}. Te ne renderò merito.";
            }
        }

        public Task<string> NarrateSignAsync(Dictionary<string, object> p) => Task.FromResult(NarrateSign(p));

        public string NarrateSign(Dictionary<string, object> p)
        {
            var name = p.TryGetValue("warlock", out var w) ? w?.ToString() : "Il warlock";
            var answer = p.TryGetValue("risposta", out var a) ? a?.ToString() : "taci";
            return answer switch
            {
                "taci" => _random.Pick(new[] { $"La candela si spense, e nessuno rispose a {name}.", $"{name} aspettò tutta la notte. Solo silenzio." }),
                "concedi col prezzo" => $"{name} si svegliò col potere promesso, e con qualcosa in meno.",
                "rilancia" => $"Il marchio di {name} bruciò come una stella: aveva chiesto poco, ricevette troppo.",
                "sostituisci" => $"{name} chiese una cosa e ne ricevette un'altra. Ringraziò lo stesso, a denti stretti.",
                _ => $"In sogno, {name} sentì una voce rispondere. Al risveglio, il dono era lì."
            };
        }
    }
}
