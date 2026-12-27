// Loc.Pt.Sects.cs
// Portuguese for the sect text corpus: SectInfo (lore, passives, actives,
// buildings, units, technology, short names), the canon active Name/Description
// specs authored in SectLeverEffects.Alanthor.cs (wrapped once at the SectInfo
// display boundary — the data layer stays English), and the SectRadii reach
// labels that ride along in the composed tooltip.

using System.Collections.Generic;

namespace TheWaningBorder.Core.Localization
{
    public static partial class Loc
    {
        private static void AddSects(Dictionary<string, string> t)
        {
            // ── Sect short names (SectInfo.ShortName — display only; the
            //    "Sect_*" ids never pass through here) ─────────────────────
            t["Antiquity"]   = "Antiguidade";
            t["Renewal"]     = "Renovação";
            t["Fortitude"]   = "Fortitude";
            t["Reclamation"] = "Recuperação";
            t["Silence"]     = "Silêncio";
            t["Justice"]     = "Justiça";
            t["Veneration"]  = "Veneração";
            t["Witness"]     = "Testemunha";
            t["War"]         = "Guerra";
            t["Ash"]         = "Cinzas";
            t["Ruin"]        = "Ruína";
            t["Wrath"]       = "Ira";

            // ── Lore ────────────────────────────────────────────────────────
            t["Keepers of every name that fell to the Border; the dead tally the living's enemies."] =
                "Guardiões de cada nome que tombou perante a Fronteira; os mortos contam os inimigos dos vivos.";
            t["Healers in stone — they teach walls to forget the blows they took."] =
                "Curandeiros na pedra — ensinam as muralhas a esquecer os golpes que sofreram.";
            t["Their hymns weigh more than mortar. Where they pray, the keep does not break."] =
                "Os seus hinos pesam mais do que a argamassa. Onde rezam, a fortaleza não cede.";
            t["They wrest tools, mines, and dying soldiers back from the Veilstone's grasp."] =
                "Arrancam ferramentas, minas e soldados moribundos das garras da Veilstone.";
            t["A doctrine of stillness — to stand is to be unkillable."] =
                "Uma doutrina de quietude — quem permanece imóvel não pode ser morto.";
            t["Every wound your soldiers take is debt; their gods collect at sword-point."] =
                "Cada ferida dos teus soldados é uma dívida; os seus deuses cobram à ponta da espada.";
            t["Each kill is a hymn. Each hymn makes the next blow strike truer."] =
                "Cada morte é um hino. Cada hino faz o golpe seguinte acertar mais certeiro.";
            t["They see what others miss — the road ahead, the trap, the spy."] =
                "Veem o que aos outros escapa — o caminho adiante, a armadilha, o espião.";
            t["The forge-faith. Their barracks burn brighter and empty faster."] =
                "A fé da forja. Os seus quartéis ardem com mais brilho e esvaziam-se mais depressa.";
            t["They embrace dying. Where their dead fall, the earth keeps burning."] =
                "Abraçam o morrer. Onde os seus mortos tombam, a terra continua a arder.";
            t["They love what is broken. Walls fall easier when they sing."] =
                "Amam o que está quebrado. As muralhas caem com mais facilidade quando eles cantam.";
            t["The wounded fight harder under their banner — bleeding makes them dangerous."] =
                "Os feridos lutam com mais afinco sob o seu estandarte — sangrar torna-os perigosos.";
            t["An unknown sect."] = "Uma seita desconhecida.";

            // ── Passives (name — description, one key each) ────────────────
            t["Tally of the Lost — your units gain +dmg for each unit-type they have killed in this match."] =
                "Contagem dos Perdidos — as tuas unidades ganham +dano por cada tipo de unidade que já mataram nesta partida.";
            t["Hands That Mend — your buildings auto-repair when out of combat."] =
                "Mãos Que Remendam — os teus edifícios reparam-se automaticamente fora de combate.";
            t["Veiled Stone — your walls and towers gain bonus HP."] =
                "Pedra Velada — as tuas muralhas e torres ganham HP adicional.";
            t["Border-Hardened — your units take less damage from Border sources."] =
                "Temperados pela Fronteira — as tuas unidades sofrem menos dano de fontes da Fronteira.";
            t["Steadfast Vigil — your units gain armor while holding position."] =
                "Vigília Inabalável — as tuas unidades ganham armadura enquanto mantêm a posição.";
            t["Marked for Sentence — any unit that kills one of yours takes bonus damage from your army."] =
                "Marcado para Sentença — qualquer unidade que mate uma das tuas sofre dano adicional do teu exército.";
            t["Fervor — your unit kills grant a stacking damage and attack-rate buff."] =
                "Fervor — as mortes às mãos das tuas unidades concedem um bónus acumulável de dano e cadência de ataque.";
            t["All-Seeing — your Scout units gain extended vision."] =
                "Omnividente — as tuas unidades Batedoras ganham visão alargada.";

            // ── Legacy tier-1 active templates (SectInfo) ──────────────────
            t["Recall the Codex — enemy attack & ability cooldowns in a {0}m circle stop recovering for {1}s (Lv III also inflates their current cooldowns +50%)."] =
                "Evocar o Códice — as recargas de ataque e habilidade inimigas num círculo de {0}m param de recuperar durante {1}s (no Nv III as recargas atuais também aumentam +50%).";
            t["Heal Circle — restores {0} HP to all allied units within {1}m."] =
                "Círculo de Cura — restaura {0} HP a todas as unidades aliadas num raio de {1}m.";
            t["Bulwark — allied units in {0}m gain +{1} armor for {2}s."] =
                "Baluarte — as unidades aliadas num raio de {0}m ganham +{1} de armadura durante {2}s.";
            t["Bounty — every enemy unit in a {0}m circle dies at once; its owner is paid back its cost."] =
                "Recompensa — todas as unidades inimigas num círculo de {0}m morrem de imediato; o dono recebe de volta o seu custo.";
            t["Bounty Hunter — fast melee. Every few seconds it casts Bounty on one nearby enemy unit weaker than itself: the target dies and its owner is paid back its cost. Weak to heavy infantry."] =
                "Caçador de Recompensas — corpo a corpo rápido. De poucos em poucos segundos lança Recompensa sobre uma unidade inimiga próxima mais fraca do que ele: o alvo morre e o dono recebe de volta o seu custo. Fraco contra infantaria pesada.";
            t["Whisper-Wind — allied units in {0}m gain x{1} move-speed for {2}s."] =
                "Vento-Sussurro — as unidades aliadas num raio de {0}m ganham x{1} de velocidade durante {2}s.";
            t["Eye of the Law — reveals fog of war in a {0}m circle for {1}s."] =
                "Olho da Lei — revela o nevoeiro de guerra num círculo de {0}m durante {1}s.";
            t["Litany — allied units in {0}m gain x{1} damage for {2}s."] =
                "Litania — as unidades aliadas num raio de {0}m ganham x{1} de dano durante {2}s.";
            t["All-Seeing Gaze — reveals fog of war in a {0}m radius for {1}s."] =
                "Olhar Omnividente — revela o nevoeiro de guerra num raio de {0}m durante {1}s.";
            t["War March — allied units in {0}m gain x{1} move speed for {2}s."] =
                "Marcha de Guerra — as unidades aliadas num raio de {0}m ganham x{1} de velocidade durante {2}s.";
            t["Burning Ground — covers a {0}m circle in flame, dealing {1} dmg/s for {2}s."] =
                "Chão Ardente — cobre um círculo de {0}m em chamas, causando {1} de dano/s durante {2}s.";
            t["Profane Strike — burst {0} damage to everything in a {1}m circle."] =
                "Golpe Profano — {0} de dano instantâneo a tudo num círculo de {1}m.";
            t["Spawn Pyre — drops a burning pillar at the target, scorching {0}m for {1}s."] =
                "Invocar Pira — larga um pilar em chamas no alvo, queimando {0}m durante {1}s.";

            // ── Legacy tier-2/3 active templates (SectInfo) ────────────────
            t["Sentence — burst {0} divine damage in a {1}m circle."] =
                "Sentença — {0} de dano divino instantâneo num círculo de {1}m.";
            t["Final Sentence — massive {0} divine damage in a {1}m circle. The ultimate verdict."] =
                "Sentença Final — {0} de dano divino massivo num círculo de {1}m. O veredicto derradeiro.";
            t["Mason's Blessing — allied units in {0}m gain +{1} armor for {2}s."] =
                "Bênção do Pedreiro — as unidades aliadas num raio de {0}m ganham +{1} de armadura durante {2}s.";
            t["Reckoning of the Rebuilt — {0} crushing damage to enemies in a {1}m circle."] =
                "Juízo dos Reconstruídos — {0} de dano esmagador aos inimigos num círculo de {1}m.";
            t["Bloodfury — allied units in {0}m gain x{1} damage for {2}s."] =
                "Fúria de Sangue — as unidades aliadas num raio de {0}m ganham x{1} de dano durante {2}s.";
            t["Annihilation — {0} devastating damage to everything hostile in a {1}m circle."] =
                "Aniquilação — {0} de dano devastador a tudo o que for hostil num círculo de {1}m.";

            // ── Composed tooltip suffixes ──────────────────────────────────
            t["Cooldown: {0}s."] = "Recarga: {0}s.";
            t["Reach: {0}. Cooldown: {1}s."] = "Alcance: {0}. Recarga: {1}s.";

            // ── SectRadii reach labels ─────────────────────────────────────
            t["Single Target"] = "Alvo Único";
            t["Small (8m)"]    = "Pequeno (8m)";
            t["Medium (15m)"]  = "Médio (15m)";
            t["Large (25m)"]   = "Grande (25m)";

            // ── Active names — legacy table + canon slot names ─────────────
            t["Eye of the Law"]           = "Olho da Lei";
            t["Sentence"]                 = "Sentença";
            t["Final Sentence"]           = "Sentença Final";
            t["Heal Circle"]              = "Círculo de Cura";
            t["Mason's Blessing"]         = "Bênção do Pedreiro";
            t["Reckoning of the Rebuilt"] = "Juízo dos Reconstruídos";
            t["War March"]                = "Marcha de Guerra";
            t["Bloodfury"]                = "Fúria de Sangue";
            t["Annihilation"]             = "Aniquilação";
            t["Recall the Codex"]         = "Evocar o Códice";
            t["Deepen the Codex"]         = "Aprofundar o Códice";
            t["Seal the Codex"]           = "Selar o Códice";
            t["Bulwark"]                  = "Baluarte";
            t["Stoneveil"]                = "Véu de Pedra";
            t["Unbroken Oath"]            = "Juramento Inquebrado";
            t["Bounty"]                   = "Recompensa";
            t["Wider Bounty"]             = "Recompensa Alargada";
            t["Great Bounty"]             = "Grande Recompensa";
            t["Bounty Hunter"]            = "Caçador de Recompensas";
            t["Overtime"]                 = "Horas Extra";
            t["Plenty"]                   = "Fartura";
            t["Whisper-Wind"]             = "Vento-Sussurro";
            t["Hush"]                     = "Emudecer";
            t["Entomb"]                   = "Sepultar";
            t["Litany"]                   = "Litania";
            t["Crystal Communion"]        = "Comunhão do Cristal";
            t["Greater Communion"]        = "Comunhão Maior";
            t["All-Seeing Gaze"]          = "Olhar Omnividente";
            t["Foresight"]                = "Presciência";
            t["Unblinking Eye"]           = "Olho Que Não Pestaneja";
            t["Burning Ground"]           = "Chão Ardente";
            t["Pyre"]                     = "Pira";
            t["Ashfall"]                  = "Chuva de Cinzas";
            t["Profane Strike"]           = "Golpe Profano";
            t["Unmake"]                   = "Desfazer";
            t["Undoing"]                  = "Perdição";
            t["Spawn Pyre"]               = "Invocar Pira";
            t["Wrathfire"]                = "Fogo da Ira";
            t["Final Hour"]               = "Hora Final";
            t["Active Power"]             = "Poder Ativo";
            t["Locked"]                   = "Bloqueado";

            // Canon names authored in SectLeverEffects.Alanthor.cs (Stoneveil,
            // Bulwark and Harvest the Veil already covered above).
            t["Scour the Registry"] = "Vasculhar o Registo";
            t["Heavy Bureaucracy"]  = "Burocracia Pesada";
            t["Sew Disorder"]       = "Semear a Desordem";
            t["Hands of Plenty"]    = "Mãos da Abundância";
            t["Raise Anew"]         = "Erguer de Novo";
            t["Second Wind"]        = "Segundo Fôlego";
            t["Immovable"]          = "Inamovível";
            t["Cleanse"]            = "Purificar";
            t["Veil-Touched"]       = "Tocados pelo Véu";

            // ── Canon active descriptions (SectLeverEffects.Alanthor.cs) ───
            // Antiquity — Scour the Registry / Heavy Bureaucracy / Sew Disorder
            t["Reveal a medium area for 15s."] = "Revela uma área média durante 15s.";
            t["Reveal a large area for 15s."]  = "Revela uma área grande durante 15s.";
            t["Reveal a large area for 35s."]  = "Revela uma área grande durante 35s.";
            t["One building stops training, research and resource output for 20s."] =
                "Um edifício deixa de treinar, investigar e produzir recursos durante 20s.";
            t["All buildings in a small area stop for 20s."] =
                "Todos os edifícios numa área pequena param durante 20s.";
            t["All buildings in a large area stop for 20s."] =
                "Todos os edifícios numa área grande param durante 20s.";
            t["Units in a small area turn hostile to all other units for 8s."] =
                "As unidades numa área pequena tornam-se hostis a todas as outras unidades durante 8s.";
            t["Units in a medium area turn hostile for 20s."] =
                "As unidades numa área média tornam-se hostis durante 20s.";
            t["Units in a large area turn hostile until killed."] =
                "As unidades numa área grande tornam-se hostis até serem mortas.";

            // Renewal — Hands of Plenty / Raise Anew / Second Wind
            t["Restore 45% HP to units and buildings in a small area."] =
                "Restaura 45% de HP a unidades e edifícios numa área pequena.";
            t["Restore 45% HP in a medium area."] =
                "Restaura 45% de HP numa área média.";
            t["Restore 60% HP in a medium area, and healing continues for 10s."] =
                "Restaura 60% de HP numa área média, e a cura continua durante 10s.";
            t["Raise one free Lv 1 Watch Tower. It crumbles after 30s."] =
                "Ergue uma Torre de Vigia Nv 1 gratuita. Desmorona-se após 30s.";
            t["Raise Lv 2 Watch Towers across a small area. They crumble after 60s."] =
                "Ergue Torres de Vigia Nv 2 por uma área pequena. Desmoronam-se após 60s.";
            t["Raise a permanent Lv 3 Watch Tower. It stays until destroyed."] =
                "Ergue uma Torre de Vigia Nv 3 permanente. Permanece até ser destruída.";
            t["Units in a small area cannot drop below 1 HP for 6s."] =
                "As unidades numa área pequena não podem descer abaixo de 1 HP durante 6s.";
            t["Units in a small area cannot drop below 1 HP for 12s."] =
                "As unidades numa área pequena não podem descer abaixo de 1 HP durante 12s.";
            t["Your units in a small area take 50% less damage and cannot drop below 1 HP for 6s."] =
                "As tuas unidades numa área pequena sofrem menos 50% de dano e não podem descer abaixo de 1 HP durante 6s.";
            t["Your units in a small area take 50% less damage and cannot drop below 1 HP for 12s."] =
                "As tuas unidades numa área pequena sofrem menos 50% de dano e não podem descer abaixo de 1 HP durante 12s.";
            t["Medium area, 12s: 50% less damage taken, cannot drop below 1 HP; survivors heal 25% when it ends."] =
                "Área média, 12s: menos 50% de dano sofrido, não podem descer abaixo de 1 HP; os sobreviventes curam 25% quando termina.";
            t["Medium area, 12s; survivors heal 25% when it ends."] =
                "Área média, 12s; os sobreviventes curam 25% quando termina.";

            // Fortitude — Stoneveil / Bulwark / Immovable
            t["Veil a small area for 8s: invisible, untargetable, faster, but unable to act."] =
                "Vela uma área pequena durante 8s: invisíveis, impossíveis de alvejar, mais rápidas, mas incapazes de agir.";
            t["Veil a small area for 15s."] = "Vela uma área pequena durante 15s.";
            t["Veil a medium area for 15s; on expiry they gain +25% damage for 10s."] =
                "Vela uma área média durante 15s; ao terminar, ganham +25% de dano durante 10s.";
            t["One building gains +100% HP for 15s."] =
                "Um edifício ganha +100% de HP durante 15s.";
            t["Buildings in a small area gain +100% HP for 15s."] =
                "Os edifícios numa área pequena ganham +100% de HP durante 15s.";
            t["Buildings in a medium area gain +100% HP for 15s and reflect 20% of melee damage."] =
                "Os edifícios numa área média ganham +100% de HP durante 15s e refletem 20% do dano corpo a corpo.";
            t["Units in a small area gain +5 armor for 10s."] =
                "As unidades numa área pequena ganham +5 de armadura durante 10s.";
            t["Units in a medium area gain +8 armor for 15s."] =
                "As unidades numa área média ganham +8 de armadura durante 15s.";
            t["Units in a large area become invulnerable for 20s."] =
                "As unidades numa área grande ficam invulneráveis durante 20s.";

            // Reclamation — Harvest the Veil / Cleanse / Veil-Touched
            t["Target a resource node: 50 Supplies every 5s for 30s (300 total)."] =
                "Visa um nó de recursos: 50 Mantimentos a cada 5s durante 30s (300 no total).";
            t["Target a resource node: 75 Supplies + 20 Iron every 5s for 30s."] =
                "Visa um nó de recursos: 75 Mantimentos + 20 Ferro a cada 5s durante 30s.";
            t["Pump heavy player influence into a small area for 20s."] =
                "Injeta influência pesada do jogador numa área pequena durante 20s.";
            t["Pump heavy player influence into a medium area for 40s."] =
                "Injeta influência pesada do jogador numa área média durante 40s.";
            t["Pump heavy player influence into a large area for 40s; allies inside regenerate."] =
                "Injeta influência pesada do jogador numa área grande durante 40s; os aliados no interior regeneram.";
            t["Units in a small area take no curse damage for 15s."] =
                "As unidades numa área pequena não sofrem dano da maldição durante 15s.";
            t["Units in a medium area take no curse damage for 30s."] =
                "As unidades numa área média não sofrem dano da maldição durante 30s.";
            t["Large area, 30s, and they move 20% faster on cursed ground."] =
                "Área grande, 30s, e movem-se 20% mais depressa em terreno amaldiçoado.";

            // Antiquity — Writ of Attainder (spell ladder, 2026-09-27)
            t["Enemies in a small area take 30 damage for every one of your units they have killed, at most 120."] =
                "Os inimigos numa área pequena sofrem 30 de dano por cada unidade tua que mataram, até 120.";
            t["Enemies in a medium area take 30 damage per kill they have taken from you, at most 120."] =
                "Os inimigos numa área média sofrem 30 de dano por cada baixa que te causaram, até 120.";
            t["Enemies in a large area take 30 damage per kill, at most 120, and at least 30 regardless."] =
                "Os inimigos numa área grande sofrem 30 de dano por baixa, até 120, e pelo menos 30 em qualquer caso.";

            // ── Legacy stand-ins (SectLeverEffects.LegacyActive) ──────────
            t["Allies in a small area move 20% faster for 8s."] =
                "Os aliados numa área pequena movem-se 20% mais depressa durante 8s.";
            t["Allies in a medium area move 20% faster for 12s."] =
                "Os aliados numa área média movem-se 20% mais depressa durante 12s.";
            t["Allies in a large area move 20% faster for 12s."] =
                "Os aliados numa área grande movem-se 20% mais depressa durante 12s.";
            t["Reveal a medium area for 10s."] = "Revela uma área média durante 10s.";
            t["One enemy takes 120 true damage after a 3s telegraph."] =
                "Um inimigo sofre 120 de dano verdadeiro após um aviso de 3s.";
            t["Enemies in a medium area take 80 true damage after a 3s telegraph."] =
                "Os inimigos numa área média sofrem 80 de dano verdadeiro após um aviso de 3s.";
            t["Allies in a small area deal +20% damage for 10s."] =
                "Os aliados numa área pequena causam +20% de dano durante 10s.";
            t["Allies in a medium area deal +20% damage for 15s."] =
                "Os aliados numa área média causam +20% de dano durante 15s.";
            t["Allies in a large area deal +50% damage for 15s."] =
                "Os aliados numa área grande causam +50% de dano durante 15s.";

            // ── The Burning Hours: SectLeverEffects.Feraldis.cs ───────────
            t["Blood Levy"] =
                "Tributo de Sangue";
            t["Ashen Veil"] =
                "Véu de Cinzas";
            t["Walk the Pyre"] =
                "Caminhar na Pira";
            t["Sunder"] =
                "Fender";
            t["Seizure"] =
                "Tomada";
            t["One Chain"] =
                "Uma Só Corrente";
            t["Allies in a small area do 25% more damage for 8s, and giants among them burn no Glow."] =
                "Os aliados numa área pequena causam mais 25% de dano durante 8s, e os gigantes entre eles não queimam Glow.";
            t["Allies in a medium area do 25% more damage for 12s, and giants among them burn no Glow."] =
                "Os aliados numa área média causam mais 25% de dano durante 12s, e os gigantes entre eles não queimam Glow.";
            t["Allies in a large area do 25% more damage and gain 5 armour for 12s, and giants among them burn no Glow."] =
                "Os aliados numa área grande causam mais 25% de dano e ganham 5 de armadura durante 12s, e os gigantes entre eles não queimam Glow.";
            t["Your units in a small area mend 20% of their health. Each giant mended costs the life of one Slave or Thrall in the area; without one it is not mended."] =
                "As tuas unidades numa área pequena recuperam 20% da vida. Cada gigante curado custa a vida de um Escravo ou Servo na área; sem nenhum, não é curado.";
            t["Your units in a medium area mend 30% of their health. Each giant mended costs the life of one Slave or Thrall in the area; without one it is not mended."] =
                "As tuas unidades numa área média recuperam 30% da vida. Cada gigante curado custa a vida de um Escravo ou Servo na área; sem nenhum, não é curado.";
            t["Your units in a large area mend 40% of their health. Each giant mended costs the life of one Slave or Thrall in the area; without one it is not mended."] =
                "As tuas unidades numa área grande recuperam 40% da vida. Cada gigante curado custa a vida de um Escravo ou Servo na área; sem nenhum, não é curado.";
            t["Blood falls on a small area. For 10s every unit on the map attacks 5% faster and nobody can use an ability or a sect power."] =
                "Cai sangue sobre uma área pequena. Durante 10s todas as unidades do mapa atacam 5% mais depressa e ninguém pode usar habilidades nem poderes de seita.";
            t["Blood falls on a medium area. For 20s every unit on the map attacks 10% faster and nobody can use an ability or a sect power."] =
                "Cai sangue sobre uma área média. Durante 20s todas as unidades do mapa atacam 10% mais depressa e ninguém pode usar habilidades nem poderes de seita.";
            t["Blood falls on a large area. For 30s every unit on the map attacks 15% faster and nobody can use an ability or a sect power."] =
                "Cai sangue sobre uma área grande. Durante 30s todas as unidades do mapa atacam 15% mais depressa e ninguém pode usar habilidades nem poderes de seita.";
            t["Smoke covers a small area for 10s. Arrows and bolts at anyone in it miss 30% of the time, yours too."] =
                "O fumo cobre uma área pequena durante 10s. Flechas e virotes contra quem lá estiver falham 30% das vezes, os teus também.";
            t["Smoke covers a medium area for 15s. Arrows and bolts at anyone in it miss 30% of the time, yours too."] =
                "O fumo cobre uma área média durante 15s. Flechas e virotes contra quem lá estiver falham 30% das vezes, os teus também.";
            t["Smoke covers a large area for 15s. Arrows and bolts at anyone in it miss 50% of the time, yours too."] =
                "O fumo cobre uma área grande durante 15s. Flechas e virotes contra quem lá estiver falham 50% das vezes, os teus também.";
            t["The ground in a small area burns for 15s: 6 damage a second to everyone in it, your own units too."] =
                "O chão numa área pequena arde durante 15s: 6 de dano por segundo a todos os que lá estiverem, incluindo as tuas unidades.";
            t["The ground in a medium area burns for 30s: 6 damage a second to everyone in it, your own units too."] =
                "O chão numa área média arde durante 30s: 6 de dano por segundo a todos os que lá estiverem, incluindo as tuas unidades.";
            t["The ground in a large area burns for 30s: 6 damage a second to everyone in it, your own units too."] =
                "O chão numa área grande arde durante 30s: 6 de dano por segundo a todos os que lá estiverem, incluindo as tuas unidades.";
            t["For 10s fire cannot hurt your units in a small area, and they mend 6 health a second while they stand in fire."] =
                "Durante 10s o fogo não fere as tuas unidades numa área pequena, e recuperam 6 de vida por segundo enquanto estiverem no fogo.";
            t["For 15s fire cannot hurt your units in a medium area, and they mend 6 health a second while they stand in fire."] =
                "Durante 15s o fogo não fere as tuas unidades numa área média, e recuperam 6 de vida por segundo enquanto estiverem no fogo.";
            t["For 20s fire cannot hurt your units in a large area, and they mend 6 health a second while they stand in fire."] =
                "Durante 20s o fogo não fere as tuas unidades numa área grande, e recuperam 6 de vida por segundo enquanto estiverem no fogo.";
            t["One enemy building loses all armour for 20s."] =
                "Um edifício inimigo perde toda a armadura durante 20s.";
            t["Enemy buildings in a small area lose all armour for 20s."] =
                "Os edifícios inimigos numa área pequena perdem toda a armadura durante 20s.";
            t["Enemy buildings in a medium area lose all armour for 20s, and siege does half as much again to them."] =
                "Os edifícios inimigos numa área média perdem toda a armadura durante 20s, e o cerco causa-lhes mais metade do dano.";
            t["One enemy building loses 40% of the health it has left."] =
                "Um edifício inimigo perde 40% da vida que lhe resta.";
            t["One enemy building loses 60% of the health it has left."] =
                "Um edifício inimigo perde 60% da vida que lhe resta.";
            t["One enemy building loses 80% of the health it has left. Others in a small area around it lose 25%."] =
                "Um edifício inimigo perde 80% da vida que lhe resta. Os outros numa área pequena à volta perdem 25%.";
            t["One enemy building with 25% of its health or less becomes yours. On ground that is not yours it stands for 60s: claim the territory by then, or it falls and pays you its bounty. Never a capital, a landmark, a Temple, a sect building or a wall."] =
                "Um edifício inimigo com 25% da vida ou menos passa a ser teu. Em terreno que não é teu aguenta 60s: reclama o território até lá, ou cai e paga-te o saque. Nunca uma capital, um monumento, um Templo, um edifício de seita ou uma muralha.";
            t["One enemy building with 35% of its health or less becomes yours. On ground that is not yours it stands for 60s: claim the territory by then, or it falls and pays you its bounty. Never a capital, a landmark, a Temple, a sect building or a wall."] =
                "Um edifício inimigo com 35% da vida ou menos passa a ser teu. Em terreno que não é teu aguenta 60s: reclama o território até lá, ou cai e paga-te o saque. Nunca uma capital, um monumento, um Templo, um edifício de seita ou uma muralha.";
            t["One enemy building with 50% of its health or less becomes yours. On ground that is not yours it stands for 60s: claim the territory by then, or it falls and pays you its bounty. Never a capital, a landmark, a Temple, a sect building or a wall."] =
                "Um edifício inimigo com 50% da vida ou menos passa a ser teu. Em terreno que não é teu aguenta 60s: reclama o território até lá, ou cai e paga-te o saque. Nunca uma capital, um monumento, um Templo, um edifício de seita ou uma muralha.";
            t["For 12s allies in a small area cannot fall. Whoever has less than 10% of its health when it ends dies and bursts for 60 damage to the enemies around it."] =
                "Durante 12s os aliados numa área pequena não podem cair. Quem tiver menos de 10% da vida quando acabar morre e rebenta, com 60 de dano aos inimigos à volta.";
            t["For 15s allies in a medium area cannot fall. Whoever has less than 10% of its health when it ends dies and bursts for 60 damage to the enemies around it."] =
                "Durante 15s os aliados numa área média não podem cair. Quem tiver menos de 10% da vida quando acabar morre e rebenta, com 60 de dano aos inimigos à volta.";
            t["For 15s allies in a large area cannot fall. Whoever has less than 10% of its health when it ends dies and bursts for 60 damage to the enemies around it, and leaves blood."] =
                "Durante 15s os aliados numa área grande não podem cair. Quem tiver menos de 10% da vida quando acabar morre e rebenta, com 60 de dano aos inimigos à volta, e deixa sangue.";
            t["All the damage the enemies in a small area have done this match is shared out among them, at most 120 each."] =
                "Todo o dano que os inimigos numa área pequena causaram nesta partida é repartido entre eles, no máximo 120 a cada um.";
            t["All the damage the enemies in a medium area have done this match is shared out among them, at most 120 each."] =
                "Todo o dano que os inimigos numa área média causaram nesta partida é repartido entre eles, no máximo 120 a cada um.";
            t["All the damage the enemies in a large area have done this match is shared out among them, at most 120 each."] =
                "Todo o dano que os inimigos numa área grande causaram nesta partida é repartido entre eles, no máximo 120 a cada um.";
            t["Enemies in a small area are chained for 8s: 30% of what one suffers each of the others suffers too, at most 60 each in all."] =
                "Os inimigos numa área pequena ficam acorrentados durante 8s: 30% do que um sofre, cada um dos outros sofre também, no máximo 60 a cada um ao todo.";
            t["Enemies in a medium area are chained for 10s: 30% of what one suffers each of the others suffers too, at most 60 each in all."] =
                "Os inimigos numa área média ficam acorrentados durante 10s: 30% do que um sofre, cada um dos outros sofre também, no máximo 60 a cada um ao todo.";
            t["Enemies in a large area are chained for 12s: 30% of what one suffers each of the others suffers too, at most 60 each in all."] =
                "Os inimigos numa área grande ficam acorrentados durante 12s: 30% do que um sofre, cada um dos outros sofre também, no máximo 60 a cada um ao todo.";
            t["That building has too much health left"] =
                "Esse edifício ainda tem vida a mais";
            t["That building cannot be seized"] =
                "Esse edifício não pode ser tomado";
            t["{0} seized"] =
                "{0}: tomado";
            t["{0} seized. Claim its ground within {1} s or it falls"] =
                "{0}: tomado. Reclama o terreno em {1} s ou cai";
            t["The enemy has seized your {0}"] =
                "O inimigo tomou-te: {0}";
            t["A seized building could not be held"] =
                "Um edifício tomado não pôde ser mantido";
            t["Keeps the great units on their feet"] =
                "Mantém de pé as grandes unidades";
            t["Makes fire safe for you alone"] =
                "Torna o fogo seguro só para ti";
            t["Breaks buildings, or takes them"] =
                "Destrói edifícios, ou toma-os";
            t["Grows stronger as your own fall"] =
                "Fica mais forte à medida que os teus caem";

            // ── Unique buildings (canon four) ──────────────────────────────
            t["Reliquary — a vaulted archive. Every one standing shortens your sect-power cooldowns a little. Limit 5. Trains the Lorekeeper, researches Royal Index."] =
                "Relicário — um arquivo abobadado. Cada um de pé encurta ligeiramente as recargas dos teus poderes de seita. Limite 5. Treina o Guardião do Saber, investiga o Índice Real.";
            t["Mending Hall — an open-sided infirmary. Damaged units that walk inside heal over time. Limit 5. Trains the Scar Guard, researches Field Hospital."] =
                "Salão da Cura — uma enfermaria de lados abertos. As unidades danificadas que lá entram curam-se ao longo do tempo. Limite 5. Treina o Guarda das Cicatrizes, investiga o Hospital de Campanha.";
            t["Stonehold — a squat windowless blockhouse with the highest HP of any non-Hall structure; it blocks pathing like a wall. Limit 5. Trains the Stone Warden, researches Deep Foundations."] =
                "Bastião de Pedra — um fortim atarracado e sem janelas, com o HP mais alto de qualquer estrutura além do Hall; bloqueia a passagem como uma muralha. Limite 5. Treina o Guardião da Pedra, investiga as Fundações Profundas.";
            t["Veilworks — a smelter for cursed matter, and the only building that may be raised ON cursed ground. Limit 5. Trains the Golem Autark, researches Warden's Ledger."] =
                "Forja do Véu — uma fundição de matéria amaldiçoada, e o único edifício que pode ser erguido SOBRE terreno amaldiçoado. Limite 5. Treina o Golem Autarca, investiga o Livro-Razão do Guardião.";

            // ── Sect buildings with no bespoke case (there is no chapel aura) ──
            t["Hush Vault — a sunken stone cell. Enemy sect powers cast within its footprint cost their caster extra cooldown. Limit 5."] =
                "Cofre do Silêncio — uma cela de pedra afundada. Os poderes de seita inimigos lançados na sua área custam ao lançador recarga extra. Limite 5.";
            t["Tribunal — a raised court platform. Marked enemies that die anywhere on the map refund a little of its research cost. Limit 5."] =
                "Tribunal — uma plataforma de tribunal elevada. Os inimigos Marcados que morrem em qualquer ponto do mapa reembolsam um pouco do seu custo de investigação. Limite 5.";
            t["Choir Hall — a resonating hall. Friendly units passing through gain a short Fervor bonus. Limit 5."] =
                "Salão do Coro — um salão ressonante. As unidades aliadas que o atravessam ganham um breve bónus de Fervor. Limite 5.";
            t["Glass Spire — a thin mirrored tower that sees further than any other building. Cannot be built inside another Spire's sight. Limit 5."] =
                "Pináculo de Vidro — uma torre espelhada e esguia que vê mais longe do que qualquer outro edifício. Não pode ser construído no campo de visão de outro Pináculo. Limite 5.";

            // Stat fragments the Unit-lever description composes.
            t["+{0}% damage"]  = "+{0}% de dano";
            t["+{0} armor"]    = "+{0} de armadura";

            // ── Unit lever composition ─────────────────────────────────────
            // Whole subject phrases: Portuguese articles must agree in gender
            // with the noun, which a "Your {0} gain" template cannot do.
            t["Your all units gain "]       = "Todas as tuas unidades ganham ";
            t["Your melee units gain "]     = "As tuas unidades corpo a corpo ganham ";
            t["Your ranged units gain "]    = "As tuas unidades à distância ganham ";
            t["Your siege units gain "]     = "As tuas unidades de cerco ganham ";
            t["Your workers gain "] = "Os teus trabalhadores ganham ";
            t["Your scouts gain "]          = "Os teus batedores ganham ";
            t["Your select units gain "]    = "Certas unidades tuas ganham ";
            t["+{0}% HP"]         = "+{0}% de HP";
            t["a minor blessing"] = "uma bênção menor";

            // ── Technology (upgrade-path) text ─────────────────────────────
            t["At the chapel you can spend RP + resources to upgrade Passive (P), Building (B), Unit bonus (U), and Active power (A) — each I → II → III, scaling effects to 1.5× and 2.0× of the listed Lv I numbers.  {0}"] =
                "Na capela podes gastar RP + recursos para melhorar o Passivo (P), o Edifício (B), o bónus de Unidade (U) e o Poder ativo (A) — cada um I → II → III, escalando os efeitos para 1,5× e 2,0× dos números de Nv I indicados.  {0}";
            t["More names in the tally — stronger relics, sharper memory."] =
                "Mais nomes na contagem — relíquias mais fortes, memória mais afiada.";
            t["Deeper communion — walls knit faster, men return from death."] =
                "Comunhão mais profunda — as muralhas cicatrizam mais depressa, os homens regressam da morte.";
            t["Heavier hymns — stone grows thicker, melee endure longer."] =
                "Hinos mais pesados — a pedra torna-se mais espessa, o corpo a corpo resiste mais tempo.";
            t["Deeper ledgers — every fight is bought out, every crossing pays."] =
                "Livros mais fundos — cada combate é comprado, cada travessia rende.";
            t["Longer vigil — archers strike harder while still."] =
                "Vigília mais longa — os arqueiros atacam com mais força enquanto imóveis.";
            t["Harsher verdict — sentence falls heavier, faster."] =
                "Veredicto mais severo — a sentença cai mais pesada, mais depressa.";
            t["Higher fervor — kills bless your army with deeper rage."] =
                "Fervor mais alto — as mortes abençoam o teu exército com uma raiva mais profunda.";
            t["Farther sight — scouts see the whole map's edges."] =
                "Visão mais distante — os batedores veem até às orlas do mapa.";
            t["Hotter forges — barracks pay less and pour out faster."] =
                "Forjas mais quentes — os quartéis pagam menos e produzem mais depressa.";
            t["Brighter pyres — corpses burn longer and wider."] =
                "Piras mais brilhantes — os cadáveres ardem mais tempo e mais longe.";
            t["Sharper hands — siege strips faction walls to dust."] =
                "Mãos mais afiadas — o cerco reduz as muralhas das fações a pó.";
            t["Deeper spite — the bleeding wound deals the killing blow."] =
                "Despeito mais fundo — a ferida que sangra desfere o golpe mortal.";
            t["Deeper devotion improves every lever this sect grants."] =
                "Uma devoção mais profunda melhora todas as alavancas que esta seita concede.";
        }
    }
}
