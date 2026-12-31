// Loc.Pt.GameUI.cs
// Portuguese (European) for the in-game UI binders: actions panels, spells
// bar, top choice bar, objectives, formations, worker palette, unit roster,
// production queue, building upgrade action, religion panel, plus the
// authored GameUI prefab labels the runtime localizer applies.
// Keys are the ENGLISH source strings exactly as composed at the call sites.

using System.Collections.Generic;

namespace TheWaningBorder.Core.Localization
{
    public static partial class Loc
    {
        private static void AddGameUI(Dictionary<string, string> t)
        {
            // ── Shared ─────────────────────────────────────────────────────
            // "Cost: " is the tooltip splice marker: composer writes
            // "\n" + Loc.T("Cost: ") and the actions panels re-split on the
            // same expression.
            t["Cost: "] = "Custo: ";
            t["Not enough resources"] = "Recursos insuficientes";
            t["<color=#C08040>Not enough resources.</color>"] =
                "<color=#C08040>Recursos insuficientes.</color>";
            t["Training queue full"] = "Fila de treino cheia";
            t["Population cap reached"] = "Limite de população atingido";
            t["Production queue full"] = "Fila de produção cheia";
            t["Queued — right-click to cancel and refund"] =
                "Em fila — clique direito para cancelar e reembolsar";
            t["Research"] = "Investigação";

            // ── Unit skills (ActionsPanelPrefabBinder.Skills.cs) ───────────
            t["automatic skill"] = "perícia automática";
            t["AUTO"] = "AUTO";
            t["OFF"] = "DESL.";
            t["In effect - {0}s."] = "Em efeito - {0}s.";
            t["In effect."] = "Em efeito.";
            t["{0} more swings."] = "Faltam {0} golpes.";
            t["Recharging - {0}s."] = "A recarregar - {0}s.";
            t["Automatic use: ON"] = "Uso automático: LIGADO";
            t["Automatic use: OFF"] = "Uso automático: DESLIGADO";
            t["Automatic use: ON for {0} of {1}"] = "Uso automático: LIGADO em {0} de {1}";
            t["Right-click to turn it off."] = "Clique direito para desligar.";
            t["Right-click to turn it on."] = "Clique direito para ligar.";
            t["Right-click to turn it on for all."] = "Clique direito para ligar em todas.";
            t["Left-click to use it now."] = "Clique esquerdo para usar agora.";
            t["Ranging Shot is not ready"] = "O Tiro de Ajuste não está pronto";
            t["{0} is not ready"] = "{0} não está pronto";
            t["Galloping"] = "Galope";

            // ── ActionsPanelBinder ─────────────────────────────────────────
            t["Actions"] = "Ações";
            t["Train Units"] = "Treinar Unidades";
            t["Temple of Ridan"] = "Templo de Ridan";
            t["Age-Up Choice"] = "Escolha de Avanço de Era";
            t["Converting..."] = "A converter...";
            t["Upgrade Wall"] = "Melhorar Muralha";
            t["Bazaar Wagon"] = "Carroça do Bazar";
            t["Left-click to place hub, Right/Esc to cancel"] =
                "Clique esquerdo para colocar o núcleo, Direito/Esc para cancelar";
            t["Extend Wall"] = "Estender Muralha";
            t["Vault of Almiérra"] = "Cofre de Almiérra";
            t["Maximum 5 Reliquaries"] = "Máximo de 5 Relicários";
            t["Upgrading building  {0}%"] = "A melhorar edifício  {0}%";
            t["Temple Level {0} (Maximum) — all eras unlocked"] =
                "Templo Nível {0} (Máximo) — todas as eras desbloqueadas";
            t["Upgrading to Level {0}  {1}%"] = "A melhorar para o Nível {0}  {1}%";
            t["Advance to Era 2 first (culture choice)"] =
                "Avance primeiro para a Era 2 (escolha de cultura)";
            t["Upgrade to Level {0} (Era {1}) — {2}s"] =
                "Melhorar para o Nível {0} (Era {1}) — {2}s";
            t["Temple upgrade"] = "Melhoria do Templo";
            t["Grants +{0} Religion Points"] = "Concede +{0} Pontos de Religião";
            t["Temple upgrade started ({0}s)"] = "Melhoria do Templo iniciada ({0}s)";
            // The bar names whatever the head item is — a tech or a level-up.
            t["{0}  {1:F1}s"] = "{0}  {1:F1}s";
            t["Queued: "] = "Em fila: ";

            // Vault (VaultResourceNames stays English; translated at render).
            t["Supplies"] = "Mantimentos";
            t["Iron"] = "Ferro";
            t["Veilstone"] = "Veilstone";
            t["Glow"] = "Fulgor";

            // Resource bar income tooltip + territory overlay trade lines.
            t["Producing {0}/min"] = "A produzir {0}/min";
            t["Selling {0}/min"] = "A vender {0}/min";
            t["Territory: {0}"] = "Território: {0}";
            t["Buildings: {0}"] = "Edifícios: {0}";
            t["Trading Outposts: {0}"] = "Postos Comerciais: {0}";
            t["Trading Outposts"] = "Postos Comerciais";
            t["selling"] = "a vender";
            t["bought"] = "comprado";
            t["Vault withdrawals, caravans and loot are not counted."] =
                "Levantamentos do Cofre, caravanas e saque não são contados.";
            t["Empty"] = "Vazio";
            t["{0} +{1:F0}%"] = "{0} +{1:F0}%";
            t["Income bonus: {0}"] = "Bónus de rendimento: {0}";
            t["Income bonus: none yet — each filled step of a bar pays"] = "Bónus de rendimento: nenhum ainda — cada passo cheio de uma barra rende";
            t["{0}: locked"] = "{0}: bloqueada";
            t["{0}: empty"] = "{0}: vazia";
            t["{0}: {1} {2}/{3} ({4}/{5})"] = "{0}: {1} {2}/{3} ({4}/{5})";
            t["Pay with: {0}  (click to cycle)"] = "Pagar com: {0}  (clique para alternar)";
            t["Any resource fills a bar, one for one. A withdrawal gives back exactly what you paid in."] =
                "Qualquer recurso enche uma barra, um por um. Um levantamento devolve exatamente o que pagou.";
            t["Next bar boosts: {0}  (click to cycle)"] = "A próxima barra aumenta: {0}  (clique para alternar)";
            t["The resource a bar raises when full, chosen as it starts filling. Iron and veilstone open with the Vault's Accounts research."] =
                "O recurso que uma barra aumenta quando cheia, escolhido quando começa a encher. O ferro e o veilstone abrem com a investigação de Contas do Cofre.";
            t["Every open bar is full"] = "Todas as barras abertas estão cheias";
            t["Deposit {0} {1}"] = "Depositar {0} {1}";
            t["Fills the open bars in order ({0} / {1} / {2} / {3}), each in {4} steps. Every filled step adds {5:0.#}% to the income of the resource its bar boosts."] =
                "Enche as barras abertas por ordem ({0} / {1} / {2} / {3}), cada uma em {4} passos. Cada passo cheio acrescenta {5:0.#}% ao rendimento do recurso que a sua barra aumenta.";
            t["Withdraw All ({0})"] = "Levantar Tudo ({0})";
            t["Gives back everything paid in. Every bar empties: the bonus and the progress are lost."] =
                "Devolve tudo o que foi pago. Todas as barras se esvaziam: o bónus e o progresso perdem-se.";
            // The Vault on the standard actions panel (ActionsPanelPrefabBinder.Vault.cs).
            t["Pay with\n{0}"] = "Pagar com\n{0}";
            t["Boosts\n{0}"] = "Aumenta\n{0}";
            t["Deposit\n{0} {1}"] = "Depositar\n{0} {1}";
            t["Withdraw all\n{0}"] = "Levantar tudo\n{0}";
            t["Stored {0}"] = "Guardado {0}";
            t["{0} +{1:0.#}%"] = "{0} +{1:0.#}%";
            t["{0}  Locked"] = "{0}  Bloqueada";
            t["{0}  Empty"] = "{0}  Vazia";
            t["Bar {0} is locked. Research {1} at the Vault to open it."] =
                "A barra {0} está bloqueada. Investigue {1} no Cofre para a abrir.";
            t["Bar {0} is empty. It holds {1}; the next deposit that reaches it makes it boost {2}."] =
                "A barra {0} está vazia. Leva {1}; o próximo depósito que a alcançar fá-la aumentar {2}.";
            t["Bar {0} boosts {1}: {2} of {3} steps filled, +{4:0.#}% {1} income.\n{5} / {6} stored."] =
                "A barra {0} aumenta {1}: {2} de {3} passos cheios, +{4:0.#}% de rendimento de {1}.\n{5} / {6} guardados.";

            // ── ActionsPanelPrefabBinder ───────────────────────────────────
            // "Choreographed Volleys" is kept English deliberately — the
            // ability name is a title owned by the abilities table.
            t["Choreographed Volleys is recharging"] =
                "Choreographed Volleys está a recarregar";
            t["No Catapult ready"] =
                "Nenhuma Catapulta está pronta";
            t["A wing is already under construction"] = "Já existe uma ala em construção";

            // ── SpellsPanelBinder ──────────────────────────────────────────
            t["ABILITY"] = "HABILIDADE";
            t["Affects the caster."] = "Afeta o lançador.";
            t["Targets one unit."] = "Visa uma unidade.";
            t["Cast on one enemy unit."] = "Lança-se sobre uma unidade inimiga.";
            t["Cast on one of your units."] = "Lança-se sobre uma das tuas unidades.";
            t["Cast on one friendly unit."] = "Lança-se sobre uma unidade aliada.";
            t["Cast on one unit."] = "Lança-se sobre uma unidade.";
            t["Cast on one enemy building."] = "Lança-se sobre um edifício inimigo.";
            t["Cast on one of your buildings."] = "Lança-se sobre um dos teus edifícios.";
            t["Cast on one friendly building."] = "Lança-se sobre um edifício aliado.";
            t["Cast on one building."] = "Lança-se sobre um edifício.";
            t["Cast on one enemy unit or building."] = "Lança-se sobre uma unidade ou edifício inimigo.";

            // ── EntityTargeting (single-target spell pick) ─────────────────
            t["Pick an enemy unit"] = "Escolhe uma unidade inimiga";
            t["Pick one of your units"] = "Escolhe uma das tuas unidades";
            t["Pick a friendly unit"] = "Escolhe uma unidade aliada";
            t["Pick a unit"] = "Escolhe uma unidade";
            t["Pick an enemy building"] = "Escolhe um edifício inimigo";
            t["Pick one of your buildings"] = "Escolhe um dos teus edifícios";
            t["Pick a friendly building"] = "Escolhe um edifício aliado";
            t["Pick a building"] = "Escolhe um edifício";
            t["Pick an enemy unit or building"] = "Escolhe uma unidade ou edifício inimigo";
            t["Pick a target"] = "Escolhe um alvo";
            t["That target is dead"] = "Esse alvo está morto";
            t["That target is gone"] = "Esse alvo já não existe";
            t["That target cannot be seen"] = "Esse alvo não está visível";
            t["Walls cannot be targeted"] = "Não se pode visar muralhas";
            t["Curse structures cannot be targeted"] = "Não se pode visar estruturas da maldição";
            t["Not on your capital"] = "Não na tua capital";
            t["That building is not finished"] = "Esse edifício não está concluído";
            t["That target is already affected"] = "Esse alvo já está afetado";
            t["That building trains nothing"] = "Esse edifício não treina nada";
            t["Out of range"] = "Fora de alcance";
            t["The caster is gone"] = "O lançador já não existe";
            t["Targets an area."] = "Visa uma área.";
            t["Continuous aura around the caster."] = "Aura contínua em torno do lançador.";
            t["Affects the whole faction."] = "Afeta toda a fação.";
            t["Allies of your culture."] = "Aliados da sua cultura.";
            t["All allies."] = "Todos os aliados.";
            t["Allied cavalry."] = "Cavalaria aliada.";
            t["Enemies."] = "Inimigos.";
            t["Allied economy buildings."] = "Edifícios económicos aliados.";
            t["% damage dealt"] = "% de dano infligido";
            t["% armour"] = "% de armadura";
            t[" armour"] = " de armadura";
            t["% damage taken"] = "% de dano recebido";
            t["% move speed"] = "% de velocidade de movimento";
            t["costs {0:0.#}% of max HP over the duration"] =
                "custa {0:0.#}% da vida máxima ao longo da duração";
            t["cannot drop below {0:0.#} HP"] = "não pode descer abaixo de {0:0.#} PV";
            t[" charge damage"] = " de dano de carga";
            t["reveals fog of war"] = "revela o nevoeiro de guerra";
            t["% resource yield"] = "% de rendimento de recursos";
            t["blocks further automation"] = "impede mais automação";
            t["sight grows while standing still"] = "a visão aumenta enquanto estiver parado";
            t["% damage on the next charge"] = "% de dano na próxima carga";
            t["cannot attack while it lasts"] = "não pode atacar enquanto durar";
            t["plants a Healing Ward that slowly heals nearby allies until it is destroyed (one blow breaks it)"] =
                "planta uma Guarda Curativa que cura lentamente os aliados próximos até ser destruída (um golpe quebra-a)";
            t["Radius"] = "Raio";
            t["Range"] = "Alcance";
            t["Lasts"] = "Dura";
            t["Always on"] = "Sempre ativo";
            t["Cooldown"] = "Recarga";
            t["Passive: {0}"] = "Passiva: {0}";
            t["passive"] = "passiva";
            t["active"] = "ativa";
            t["auto"] = "auto";
            t["<i>This unit casts it by itself — you cannot trigger it.</i>"] =
                "<i>Esta unidade lança-a sozinha — não a pode ativar.</i>";
            t["<color=#C08040>Recharging — {0}s.</color>"] =
                "<color=#C08040>A recarregar — {0}s.</color>";
            t["<color=#7FB069>Ready.</color>"] = "<color=#7FB069>Pronta.</color>";
            // Spell overhaul (docs/Design/Spells.md): damage line, channel
            // line, the three effect kinds that had no text, cast bar label.
            t["Allied ranged units."] = "Unidades de ataque à distância aliadas.";
            t["deals {0:0} {1} damage"] = "inflige {0:0} de dano {1}";
            t["Channel {0:0.#}s -- a new order, a stun or death interrupts it."] =
                "Canalização de {0:0.#}s -- uma nova ordem, um atordoamento ou a morte interrompem-na.";
            t["% fire rate"] = "% de cadência de tiro";
            t["calls in a temporary army that grows with the hero's level"] =
                "convoca um exército temporário que cresce com o nível do herói";
            t["hurls every enemy in the radius into the air; enemy buildings take heavy damage"] =
                "projeta pelo ar todos os inimigos no raio; os edifícios inimigos sofrem dano pesado";
            // The Guildmaster's 2026-12-30 kit (Sects.md § Sect of Prosperity, decision 155).
            t["Largesse"] = "Largueza";
            t["Restock"] = "Reabastecer";
            t["Seize"] = "Arrematar";
            t["throws a handful of coins: enemies round the place where they fall go for them, and neither fight nor obey meanwhile"] =
                "atira um punhado de moedas: os inimigos à volta do sítio onde caem vão atrás delas e, entretanto, não lutam nem obedecem";
            t["every enemy unit that dies near him pays you {0:0}% of what it cost: its supplies"] =
                "cada unidade inimiga que morre perto dele paga-te {0:0}% do que custou: os mantimentos";
            t["its iron too from hero level {0:0}"] = "também o ferro a partir do nível de herói {0:0}";
            t["its veilstone too from hero level {0:0}"] = "também a veilstone a partir do nível de herói {0:0}";
            t["your side's units near him get {0:0} health back and lose whatever enemies have put on them"] =
                "as unidades do teu lado perto dele recuperam {0:0} de vida e livram-se do que os inimigos lhes fizeram";
            t["the {0:0} enemy soldiers nearest to him are yours for good; no heroes, great units, Workers or Scouts"] =
                "os {0:0} soldados inimigos mais próximos dele passam a ser teus para sempre; heróis, grandes unidades, trabalhadores e batedores não";
            t["{0} OPENS THE VAULT — {1} enemy soldiers change sides!"] =
                "{0} ABRE O COFRE — {1} soldados inimigos mudam de lado!";
            // His kit of 2026-11-10: Stake and Windfall, which nobody has any more.
            t["the extractor under the hero pays +{0:0.#}% until it takes damage"] =
                "o extrator sob o herói rende +{0:0.#}% até sofrer dano";
            t["everything that dies near the hero, his own side included, pays you {0:0}% of its cost"] =
                "tudo o que morre perto do herói, incluindo o seu próprio lado, paga-te {0:0}% do seu custo";
            t["{0} calls a WINDFALL — every death near the Guildmaster pays!"] =
                "{0} invoca uma MARÉ DE SORTE — cada morte perto do Mestre da Guilda paga!";
            t["casting {0:0.0}s"] = "a lançar {0:0.0}s";
            t["melee"] = "corpo a corpo";
            t["ranged"] = "à distância";
            t["siege"] = "de cerco";
            t["true"] = "verdadeiro";
            t["magic"] = "mágico";
            // Religion panel: power level and damage of the current spec.
            t["Level {0}"] = "Nível {0}";
            t["Damage: {0:0} {1}"] = "Dano: {0:0} {1}";

            // ── TopChoiceBar ───────────────────────────────────────────────
            t["Select Culture"] = "Selecionar Cultura";
            t["SELECT CULTURE"] = "SELECIONAR CULTURA";
            t["NOT AVAILABLE YET"] = "AINDA NÃO DISPONÍVEL";
            t["Choose one"] = "Escolha um";
            t["Cancel (Esc)"] = "Cancelar (Esc)";
            t["Choose your culture"] = "Escolha a sua cultura";
            t["Advances the faction to Era 2 and unlocks its Age 1 buildings, units and upgrades."] =
                "Avança a fação para a Era 2 e desbloqueia os seus edifícios, unidades e melhorias da Idade 1.";
            t["<color=#C08040>Finish your special building first.</color>"] =
                "<color=#C08040>Termine primeiro o seu edifício especial.</color>";
            t["<i>One special building per faction — this choice is final.</i>"] =
                "<i>Um edifício especial por fação — esta escolha é definitiva.</i>";
            t["Choose your culture — this advances your faction to Era 2.   Cost: "] =
                "Escolha a sua cultura — isto avança a sua fação para a Era 2.   Custo: ";
            t["Not enough resources to advance.   Cost: "] =
                "Recursos insuficientes para avançar.   Custo: ";
            t["Advancing {0}%"] = "A avançar {0}%";
            t["{0} is coming soon"] = "{0} estará disponível em breve";
            t["Not enough resources to advance"] = "Recursos insuficientes para avançar";

            // ── CultureConfig (Names[]/Descriptions[] stay English) ────────
            // Culture names are proper nouns and fall back unchanged; listed
            // here so coverage is explicit. "None" is deliberately absent —
            // it never renders as a culture name and a generic "None" entry
            // could mis-gender other domains.
            t["Runai"] = "Runai";
            t["Alanthor"] = "Alanthor";
            t["Feraldis"] = "Feraldis";
            t["Nomadic traders and explorers.\nBonus: Trade routes, mobile outposts."] =
                "Comerciantes e exploradores nómadas.\nBónus: Rotas comerciais, postos avançados móveis.";
            t["Industrial forgemasters.\nBonus: Superior metal processing, fortifications."] =
                "Mestres-ferreiros industriais.\nBónus: Processamento de metal superior, fortificações.";
            t["Fierce warband culture.\nBonus: Hunting bonuses, aggressive units."] =
                "Cultura de hostes ferozes.\nBónus: Bónus de caça, unidades agressivas.";

            // ── ObjectivesPanelBinder ──────────────────────────────────────
            t["Show the objectives"] = "Mostrar os objetivos";
            t["Hide the objectives"] = "Esconder os objetivos";
            t["<s>1. Build a special building</s>"] =
                "<s>1. Construa um edifício especial</s>";
            t["1. Build a special building - under construction"] =
                "1. Construa um edifício especial - em construção";
            t["1. Build a special building (Vault / Keep)"] =
                "1. Construa um edifício especial (Cofre / Fortaleza)";
            t["<s>2. Select a culture and age up</s>"] =
                "<s>2. Selecione uma cultura e avance de era</s>";
            t["2. Advancing to Era 2 - {0}%"] = "2. A avançar para a Era 2 - {0}%";
            t["2. Select a culture and age up"] = "2. Selecione uma cultura e avance de era";
            t["Pacify"] = "Pacificar";
            t["Destroy"] = "Destruir";
            t["Purify"] = "Purificar";
            // Step 3: the ways to win (decision 54)
            t["3. Win the match, any one way:"] = "3. Vença a partida, de qualquer uma destas formas:";
            t["   Conquest - rivals left ({0}/{1})"] = "   Conquista - rivais restantes ({0}/{1})";
            t["<s>   Conquest - rivals left ({0}/{1})</s>"] = "<s>   Conquista - rivais restantes ({0}/{1})</s>";
            t["   Sanctum dominion - held {0}/{1}"] = "   Domínio dos Santuários - detidos {0}/{1}";
            t["   Sanctum dominion - held {0}/{1}, you win in {2}"] =
                "   Domínio dos Santuários - detidos {0}/{1}, vence em {2}";
            t["   Sanctum dominion - held {0}/{1}, {2} wins in {3}"] =
                "   Domínio dos Santuários - detidos {0}/{1}, {2} vence em {3}";
            t["   Shardroot"] = "   Shardroot";
            t["   Shardroot - ruins explored ({0}/{1})"] = "   Shardroot - ruínas exploradas ({0}/{1})";
            t["     enshrined in your Temple - you ascend in {0}"] =
                "     consagrado no seu Templo - ascende em {0}";
            t["     enshrined by {0} - ascends in {1}"] = "     consagrado por {0} - ascende em {1}";
            t["     carried by your hero - enshrine it in the Temple"] =
                "     levado pelo seu herói - consagre-o no Templo";
            t["     carried by {0}"] = "     levado por {0}";
            t["     found - send a hero to take it"] = "     encontrado - envie um herói para o tomar";
            t["     hidden - explore ruins to find it"] = "     escondido - explore ruínas para o encontrar";
            t["     loose - no one holds it"] = "     solto - ninguém o detém";

            // ── FormationsPanelBinder (Labels[]/Tips[] stay English) ───────
            t["FORMATION  (X to cycle)"] = "FORMAÇÃO  (X para alternar)";
            t["Box"] = "Quadrado";
            t["Line"] = "Linha";
            t["Wedge"] = "Cunha";
            t["Stagger"] = "Escalonada";
            t["<b>Box</b>\nCompact rectangle. The all-round default — good for moving a mixed group without exposing a flank."] =
                "<b>Quadrado</b>\nRetângulo compacto. A opção padrão — boa para mover um grupo misto sem expor um flanco.";
            t["<b>Line</b>\nWide, shallow rank. Maximises how many units can shoot or engage at once; fragile if hit from the side."] =
                "<b>Linha</b>\nFileira larga e pouco profunda. Maximiza quantas unidades podem disparar ou combater ao mesmo tempo; frágil se atingida de lado.";
            t["<b>Wedge</b>\nArrowhead. Concentrates the leading edge for a charge that punches through a line."] =
                "<b>Cunha</b>\nPonta de seta. Concentra a frente para uma carga que rompe uma linha.";
            t["<b>Stagger</b>\nOffset rows. Spreads the group out so area damage and siege hit fewer units at a time."] =
                "<b>Escalonada</b>\nFilas desfasadas. Dispersa o grupo para que o dano de área e o cerco atinjam menos unidades de cada vez.";

            // ── Stances (ActionsPanelPrefabBinder; display names since
            //    2026-11-18: Aggressive / Standard / Defensive) ─────────────
            t["Aggressive"] = "Agressiva";
            t["Standard"] = "Padrão";
            t["Defensive"] = "Defensiva";
            t["<b>Aggressive</b>  [G]\nEngages any enemy it can see and pursues it, then walks back to its post."] =
                "<b>Agressiva</b>  [G]\nAtaca qualquer inimigo que veja e persegue-o, depois volta ao seu posto.";
            t["<b>Standard</b>  [D]\nReturns fire: fights back against whatever attacks it, if it can reach it from where it stands. Never pursues."] =
                "<b>Padrão</b>  [D]\nResponde ao fogo: luta contra o que a ataca, se o alcançar de onde está. Nunca persegue.";
            t["<b>Defensive</b>  [H]\nCompletely passive: does not return fire and never moves on its own. Your orders still work."] =
                "<b>Defensiva</b>  [H]\nTotalmente passiva: não responde ao fogo e nunca se move por si. As tuas ordens continuam a funcionar.";
            t["Aggressive stance"] = "Postura agressiva";
            t["Standard stance"] = "Postura padrão";
            t["Defensive stance"] = "Postura defensiva";

            // ── The worker's religion build panel (2026-11-18) ────────────
            t["Sect of {0}"] = "Seita de {0}";
            t["This sect has no building yet."] = "Esta seita ainda não tem edifício.";
            t["Not available."] = "Indisponível.";

            // ── WorkerPanelBinder ─────────────────────────────────────────
            t["Build Structure"] = "Construir Estrutura";
            t["Left-click to place, Right/Esc to cancel"] =
                "Clique esquerdo para colocar, Direito/Esc para cancelar";

            // ── UnitRosterPanelBinder ──────────────────────────────────────
            t["In production."] = "Em produção.";
            t["#{0} in queue — right-click to cancel and refund."] =
                "N.º {0} na fila — clique direito para cancelar e reembolsar.";
            t["Recall control group (twice: go to it)"] = "Chamar grupo de controlo (duas vezes: ir até ele)";
            t["Save selection as control group"] = "Guardar a seleção como grupo de controlo";
            t["Add selection to control group"] = "Juntar a seleção ao grupo de controlo";
            t["Select all identical units"] = "Selecionar todas as unidades iguais";
            t["Select all identical units on the map"] = "Selecionar todas as unidades iguais no mapa";
            t["Sect powers"] = "Poderes das seitas";
            t["Menu / cancel"] = "Menu / cancelar";
            t["Double-click"] = "Duplo clique";
            t["Ctrl + Double-click"] = "Ctrl + Duplo clique";
            t["Click a key, then press the new one. Esc cancels. Changes save at once. The entries in gold are fixed."] =
                "Clique numa tecla e prima a nova. Esc cancela. As alterações são guardadas de imediato. As entradas a dourado são fixas.";
            t["Select nearest Litharch"] = "Selecionar o Litarca mais próximo";
            t["Select all military units"] = "Selecionar todas as unidades militares";
            t["You have no Litharch"] = "Não tem nenhum Litarca";
            t["You have no military units"] = "Não tem unidades militares";
            t["Follow camera on"] = "Câmara a seguir: ligada";
            t["Follow camera off"] = "Câmara a seguir: desligada";
            t["Follow camera on / off"] = "Câmara a seguir (ligar / desligar)";
            t["Click to show this unit type's stats and skills. Click again for the whole selection."] =
                "Clique para ver as estatísticas e as habilidades deste tipo de unidade. Clique de novo para ver toda a seleção.";

            // ── BuildingUpgradeAction ──────────────────────────────────────
            t["Upgrading\n{0}%"] = "A melhorar\n{0}%";
            t["Upgrade in progress"] = "Melhoria em curso";
            t["Upgrade\nqueued"] = "Melhoria\nem fila";
            t["Upgrade queued"] = "Melhoria em fila";
            t["It starts when this building finishes what it is working on. "
              + "Right-click its slot in the queue to cancel and refund."] =
                "Começa quando este edifício terminar o que está a fazer. Clique direito "
              + "no seu lugar na fila para cancelar e reembolsar.";
            t["{0}% complete"] = "{0}% concluído";
            t["Upgrade\nLv {0}"] = "Melhorar\nNv {0}";
            t["Upgrade to Level {0}"] = "Melhorar para o Nível {0}";
            // Faction-wide building levels (2026-10-19).
            t["Upgrade to Level {0} (every building of this type)"] =
                "Melhorar para o Nível {0} (todos os edifícios deste tipo)";
            t["Upgrading at another building of this type"] = "A melhorar noutro edifício deste tipo";
            t["A level-up raises every building of this type you own, so only one runs at a time. "
              + "This one rises with it."] =
                "Uma melhoria eleva todos os edifícios deste tipo que possui, por isso só corre uma "
              + "de cada vez. Este sobe com ela.";
            t["Applies to all {0} buildings of this type you own, and every one you build later."] =
                "Aplica-se aos {0} edifícios deste tipo que possui e a todos os que construir depois.";
            t["Another building of this type is already upgrading"] =
                "Outro edifício deste tipo já está a ser melhorado";
            // A building that becomes another (decision 150).
            t["Upgrade to {0}"] = "Melhorar para {0}";
            t["Room for {0} foot soldiers, who shoot from inside"] = "Lugar para {0} soldados a pé, que disparam lá de dentro";
            t["It stands at level {0} at once, like those you have."] = "Fica logo no nível {0}, como as que já possui.";
            t["Done in {0:0} s, without a Worker. It keeps watch meanwhile."] = "Pronta em {0:0} s, sem precisar de um Trabalhador. Entretanto continua a vigiar.";
            t["<color=#C08040>Only in territory you own.</color>"] = "<color=#C08040>Só em território seu.</color>";
            t["Not enough resources for all of them: {0} of {1} are being upgraded"] = "Recursos insuficientes para todas: {0} de {1} estão a ser melhoradas";
            // Decision 42 (2026-11-09): one crystal, Trading Outposts beside any node, stop extracting.
            t["Economy per territory"] = "Economia por território";
            t["Per minute"] = "Por minuto";
            t["No territory yet."] = "Ainda sem território.";
            t["of which Trading Outposts"] = "dos quais Entrepostos Comerciais";
            t["+{0} more"] = "+{0} mais";
            // Decision 55 (2026-11-11): the Farm and the Market.
            t["Farms ({0}, {1} Workers)"] = "Quintas ({0}, {1} Trabalhadores)";
            t["Farms ({0}, {1} Workers, field {2}%)"] = "Quintas ({0}, {1} Trabalhadores, campo {2}%)";
            // The Farm's crop ring while placing (decision 57, FarmYieldPreview).
            t["Yield {0}% ({1} supplies/min with every Worker)"] = "Rendimento {0}% ({1} mantimentos/min com todos os Trabalhadores)";
            t["Farm {0}% → {1}%"] = "Quinta {0}% → {1}%";
            t["Market"] = "Mercado";
            t["The Market spends {0} supplies a minute in all ({1} on {2})."] = "O Mercado gasta {0} mantimentos por minuto no total ({1} em {2}).";
            t["Fixed price: {0} supplies for 1 {1}. Nothing is bought while the bank cannot pay."] = "Preço fixo: {0} mantimentos por 1 de {1}. Nada é comprado enquanto o tesouro não puder pagar.";
            t["Buy less {0}"] = "Comprar menos {0}";
            t["Buy more {0}"] = "Comprar mais {0}";
            t["-{0} a minute (Shift: -{1})."] = "-{0} por minuto (Shift: -{1}).";
            t["+{0} a minute (Shift: +{1}). No ceiling: the bank is the only limit."] = "+{0} por minuto (Shift: +{1}). Sem teto: o único limite é o tesouro.";
            t["Buying {0} {1} a minute for {2} supplies"] = "A comprar {0} de {1} por minuto por {2} mantimentos";
            t["Click to stop buying it."] = "Clica para deixar de comprar.";
            t["Every iron and veilstone slot your Mines and Veilstone Mines work pays +20%."] = "Cada nó de ferro e veilstone trabalhado pelas tuas Minas e Minas de Veilstone rende +20%.";
            t["Every iron and veilstone slot your Mines and Veilstone Mines work pays +40% (replaces Deep Shafts)."] = "Cada nó de ferro e veilstone trabalhado pelas tuas Minas e Minas de Veilstone rende +40% (substitui Poços Profundos).";
            t["Trade Charters"] = "Cartas de Comércio";
            t["Shard Tools"] = "Ferramentas de Estilhaço";
            t["Shard Pylons"] = "Pilares de Estilhaço";
            t["Shard Chains"] = "Correntes de Estilhaço";
            t["Shard Axeheads"] = "Cabeças de Machado de Estilhaço";
            t["Shard Blades"] = "Lâminas de Estilhaço";
            t["Shard Shot"] = "Projéteis de Estilhaço";
            t["Shard Weapons"] = "Armas de Estilhaço";
            t["Shard-Tipped Javelins"] = "Dardos com Ponta de Estilhaço";
            t["Shard Lances"] = "Lanças de Estilhaço";
            t["Runai Foundry"] = "Fundição Runai";
            t["Idle — its node is spent, cursed, or not in your ground."] = "Inativo — o seu nó está esgotado, amaldiçoado ou fora do teu território.";
            t["per minute, never drawn from its node"] = "por minuto, sem nunca gastar o nó";
            t["Holds its node: the node stops at its last unit and this post keeps paying."] = "Segura o seu nó: o nó pára na última unidade e este posto continua a render.";
            t["{0} in {1} ran dry — raise a Trading Outpost beside it within {2} minutes or it is lost"] = "{0} em {1} esgotou — ergue um Entreposto Comercial ao lado dentro de {2} minutos ou perde-se";
            t["{0} in {1} is worked out — its Trading Outposts keep it, the extractor collapsed"] = "{0} em {1} está esgotado — os Entrepostos Comerciais mantêm-no, o extrator colapsou";
            t["{0} in {1} ran dry — the buildings working it collapsed"] = "{0} em {1} esgotou — os edifícios que o exploravam colapsaram";
            t["{0} in {1} ran dry — the building working it is depleted"] = "{0} em {1} esgotou — o edifício que o explorava ficou esgotado";
            t["{0} in {1} ran dry"] = "{0} em {1} esgotou";
            t["A supply node"] = "Um nó de mantimentos";
            t["An iron node"] = "Um nó de ferro";
            t["A veilstone outcrop"] = "Um afloramento de veilstone";
            t["the wilds"] = "as terras selvagens";
            t["{0} (Depleted)"] = "{0} (Esgotado)";
            t["Depleted — its supply node ran dry. It pays nothing."] = "Esgotado — o seu nó de mantimentos esgotou. Não rende nada.";
            t["Post {0} of {1} beside its node"] = "Posto {0} de {1} junto ao seu nó";
            t["Falls with its node when the node runs dry — stop its extractor in time."] = "Cai com o seu nó quando este se esgota — para o extrator a tempo.";
            t["Research Trade Charters at the Fortress (level 3) first."] = "Investiga primeiro as Cartas de Comércio na Fortaleza (nível 3).";
            t["Stands on a free side of a supply, iron or veilstone node, up to {0} per node. Trickles that node's resource without drawing on it, for as long as the node lives."] = "Fica num lado livre de um nó de mantimentos, ferro ou veilstone, até {0} por nó. Rende o recurso desse nó sem o gastar, enquanto o nó existir.";
            t["Each further post beside the same node costs {0} to build; a new node starts at base price."] = "Cada posto adicional junto ao mesmo nó custa {0} a construir; um nó novo começa no preço base.";
            t["The Runai do not mine veilstone — raise a Sanctuary on it"] = "Os Runai não mineram veilstone — ergue um Santuário sobre ele";
            t["This node is cursed or mined out"] = "Este nó está amaldiçoado ou esgotado";
            t["Trading Outposts must stand beside a living resource node"] = "Os Entrepostos Comerciais têm de ficar ao lado de um nó de recursos ativo";
            t["Trading Outposts must stand on a free side of a living resource node"] = "Os Entrepostos Comerciais têm de ficar num lado livre de um nó de recursos ativo";
            t["Research Trade Charters at the Fortress first"] = "Investiga primeiro as Cartas de Comércio na Fortaleza";
            t["Alanthor. Unlocks the Trading Outpost: up to four beside any supply, iron or veilstone node, each trickling that node's resource without ever drawing on it, for as long as the node lives."] = "Alanthor. Desbloqueia o Entreposto Comercial: até quatro junto a qualquer nó de mantimentos, ferro ou veilstone, cada um a render o recurso desse nó sem nunca o gastar, enquanto o nó existir.";
            t["Weapon tier 4: melee units deal a further +75% damage."] = "Armas de nível 4: as unidades corpo a corpo causam mais +75% de dano.";
            t["Arrow tier 4: ranged units deal a further +75% damage."] = "Flechas de nível 4: as unidades de ataque à distância causam mais +75% de dano.";
            t["Weapon tier 4: cavalry deal a further +75% damage."] = "Armas de nível 4: a cavalaria causa mais +75% de dano.";
            t["Munition tier 4: siege engines deal a further +75% damage."] = "Munições de nível 4: as máquinas de cerco causam mais +75% de dano.";
            t["Unlocks the shard weapon tier at every Feraldis trainer."] = "Desbloqueia o nível de armas de estilhaço em todos os centros de treino Feraldis.";
            t["Forging & weapons"] = "Forja e armas";
            // Trading Outpost side slots, ramp and levels (2026-10-04).
            t["Trades x{0} — spends and earns that much more per minute."] =
                "Comercia x{0} — gasta e ganha tanto mais por minuto.";
            t["Raises this building's stats and unlocks its next tier of units and research."] =
                "Aumenta as estatísticas deste edifício e desbloqueia o próximo escalão de unidades e investigação.";
            t["Not enough resources to upgrade"] = "Recursos insuficientes para melhorar";
            t["Choose a culture before upgrading buildings"] =
                "Escolha uma cultura antes de melhorar edifícios";
            t["Building is already at max level"] = "O edifício já está no nível máximo";

            // ── ReligionPanelBinder ────────────────────────────────────────
            t["Religion Points: "] = "Pontos de Religião: ";
            t["Temple Lv {0} - upgrading {1}%"] = "Templo Nv {0} - a melhorar {1}%";
            t["Temple Lv {0} - power tier {1}"] = "Templo Nv {0} - escalão de poder {1}";
            t["No slot"] = "Sem espaço";
            t["Adopt a sect"] = "Adotar uma seita";
            t["Sect level {0}. Every unlocked power of the sect is cast at this level."] =
                "Nível da seita {0}. Todos os poderes desbloqueados da seita são lançados a este nível.";
            t["Sect level {0}: every unlocked power of the sect is cast at this level."] =
                "Nível da seita {0}: todos os poderes desbloqueados da seita são lançados a este nível.";
            t["Sect level"] = "Nível da seita";
            t["Spent on the Temple, sects, sect powers and sect heroes."] =
                "Gastos no Templo, nas seitas, nos poderes e nos heróis de seita.";
            t["{0}  Tier {1}"] = "{0}  Escalão {1}";
            t["Cast: "] = "Lançar: ";
            t["Ready in {0}s"] = "Pronta em {0}s";
            t["Active {0}/3"] = "Ativa {0}/3";
            t["Locked — raise the sect's Active lever to Lv {0}."] =
                "Bloqueada — suba a alavanca de Ativas da seita para o Nv {0}.";
            t["<color=#7FB069>Ready — click, then pick a target on the map.</color>"] =
                "<color=#7FB069>Pronta — clique e depois escolha um alvo no mapa.</color>";
            t["<i>Glow allocated: cooldowns halved.</i>"] =
                "<i>Fulgor atribuído: recargas reduzidas para metade.</i>";
            t["<i>Right-click the slot to allocate Glow (halves cooldowns).</i>"] =
                "<i>Clique direito no espaço para atribuir Fulgor (reduz as recargas para metade).</i>";
            t["<i>Left-click: cast the highest ready active. Right-click: toggle Glow allocation (halves cooldowns).</i>"] =
                "<i>Clique esquerdo: lança a ativa pronta mais alta. Clique direito: alterna a atribuição de Fulgor (reduz as recargas para metade).</i>";
            t["<b>No slot</b>"] = "<b>Sem espaço</b>";
            t["<i>Coming soon.</i>"] = "<i>Disponível em breve.</i>";
            t["Passive"] = "Passiva";
            t["Active {0}"] = "Ativa {0}";
            t["Unit"] = "Unidade";
            t["<b>{0} — passive</b>"] = "<b>{0} — passiva</b>";
            t["<color=#7FB069>Active — always on, no cooldown.</color>"] =
                "<color=#7FB069>Ativa — sempre ligada, sem recarga.</color>";
            t["<color=#C08040>Dormant — your Temple is down.</color>"] =
                "<color=#C08040>Adormecida — o seu Templo está destruído.</color>";
            t["{0} - coming soon"] = "{0} - disponível em breve";
            t["{0} - {1} RP"] = "{0} - {1} PR";
            t["{0} - need materials"] = "{0} - faltam materiais";
            t["{0} - adopted"] = "{0} - adotada";
            t["{0} - need {1} RP (have {2})"] = "{0} - precisa de {1} PR (tem {2})";
            t["{0} - no free slot"] = "{0} - sem espaço livre";
            t["{0} - unavailable"] = "{0} - indisponível";
            t["Not enough Religion Points"] = "Pontos de Religião insuficientes";
            t["Sect already adopted"] = "Seita já adotada";
            t["This sect is coming soon"] = "Esta seita estará disponível em breve";
            t["Cannot adopt this sect"] = "Não é possível adotar esta seita";
            t["No Glow stored in the Temple"] = "Não há Fulgor armazenado no Templo";

            // ── Authored GameUI prefab labels (runtime localizer) ──────────
            t["RELIGION"] = "RELIGIÃO";
            t["CHOOSE A SECT"] = "ESCOLHA UMA SEITA";
            t["Empty slot"] = "Espaço vazio";
            t["Sect"] = "Seita";
            t["Cancel"] = "Cancelar";
            t["Idle"] = "Inativos";
            t["Idle builders: {0}"] = "Construtores inativos: {0}";
            // Resource panel rates and the religion breakdown (2026-11-18).
            t["The coloured number under the amount is the income per minute."] =
                "O número colorido por baixo da quantidade é o rendimento por minuto.";
            t["{0} points/min"] = "{0} pontos/min";
            t["{0} RP/min"] = "{0} PR/min";
            t["Monuments held ({0})"] = "Monumentos detidos ({0})";
            t["Sanctums held ({0})"] = "Santuários detidos ({0})";
            // The religion menu is locked in Age 0 (2026-11-18).
            t["Religion (R)"] = "Religião (R)";
            t["Unlocks in Age 1."] = "Desbloqueia na Era 1.";
            t["Age 1"] = "Era 1";
            t["Religion unlocks in Age 1."] = "A religião desbloqueia na Era 1.";
            t["Temple"] = "Templo";
            t["Build a Temple of Ridan to unlock it."] = "Constrói um Templo de Ridan para o desbloquear.";
            t["Build a Temple of Ridan to unlock religion."] = "Constrói um Templo de Ridan para desbloquear a religião.";
            t["OBJECTIVES"] = "OBJETIVOS";
            t["Choose a Culture to specialize in"] =
                "Escolha uma Cultura em que se especializar";
            t["{0} units"] = "{0} unidades";
        }
    }
}
