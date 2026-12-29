// Loc.Pt.Data.cs
// Portuguese (European) translations for DATA-DRIVEN text: strings authored
// in the tech-tree ScriptableObject assets (unit/building/tech), the loading
// tips, map infos and scenario infos. The data files stay English; display
// code looks the English string up here at render time.
// KEYS ARE BYTE-EXACT copies of the English source strings. Use the indexer,
// never t.Add() (the same string can appear in several domains).

using System.Collections.Generic;

namespace TheWaningBorder.Core.Localization
{
    public static partial class Loc
    {
        private static void AddData(Dictionary<string, string> t)
        {
            // ============================================================
            // Tech-tree SOs (originally TechTree.json, deleted 2026-10-03) — building / unit / tech names
            // ============================================================
            t["Hut"] = "Cabana";
            t["Shelter"] = "Abrigo";
            t["Fortress"] = "Fortaleza";
            t["Gatherer's Hut"] = "Cabana do Recoletor";
            t["Barracks"] = "Quartel";
            t["Archery Range"] = "Campo de Tiro com Arco";
            t["Vault of Almiérra"] = "Cofre de Almiérra";
            t["Worker"] = "Trabalhador";
            t["Crossbowman"] = "Besteiro";
            t["Longbowman"] = "Arqueiro de Arco Longo";
            t["Advance to Era II"] = "Avançar para a Era II";
            t["Iron Surveying I"] = "Prospeção de Ferro I";
            t["Iron Survey II"] = "Prospeção de Ferro II";
            t["Iron Survey III"] = "Prospeção de Ferro III";
            t["Veilstone Survey I"] = "Prospeção de Veilstone I";
            t["Veilstone Survey II"] = "Prospeção de Veilstone II";
            t["Raiding I"] = "Pilhagem I";
            t["Raiding II"] = "Pilhagem II";
            t["Raiding III"] = "Pilhagem III";
            t["Iron Plunder"] = "Saque de Ferro";
            t["Veilstone Plunder"] = "Saque de Veilstone";
            t["Iron reinforcements"] = "Reforços de ferro";
            t["Veilstone walls"] = "Muralhas de Veilstone";
            t["Stone Tools"] = "Ferramentas de Pedra";
            t["Iron Tools"] = "Ferramentas de Ferro";
            t["Veilstone Tools"] = "Ferramentas de Veilstone";
            t["Mason Guild"] = "Guilda dos Pedreiros";
            t["Scouting Celestarii"] = "Exploração Celestarii";
            t["Armed Scouts"] = "Batedores Armados";
            t["Conscription"] = "Conscrição";
            t["Stone Weapons"] = "Armas de Pedra";
            t["Stone-Tipped Arrows"] = "Flechas com Ponta de Pedra";
            t["Fletching"] = "Empenamento";
            t["Second Coffer"] = "Segundo Cofre";
            t["Third Coffer"] = "Terceiro Cofre";
            t["Fourth Coffer"] = "Quarto Cofre";
            t["Swift Caravans"] = "Caravanas Céleres";
            t["Iron Accounts"] = "Contas de Ferro";
            t["Trade Ledgers"] = "Livros de Comércio";
            t["Merchant Houses"] = "Casas Mercantis";
            t["Alanthor. Every Trading Outpost trickles 40% more."] = "Alanthor. Cada Entreposto Comercial rende mais 40%.";
            t["Alanthor. Every Trading Outpost trickles twice as much as without the ledgers."] = "Alanthor. Cada Entreposto Comercial rende o dobro do que rendia sem os livros.";
            t["Veilstone Accounts"] = "Contas de Veilstone";
            t["Heightened Masses"] = "Missas Elevadas";
            t["Warrior Priests"] = "Sacerdotes Guerreiros";
            t["Pious Masses"] = "Missas Piedosas";
            t["Fervored Masses"] = "Missas Fervorosas";
            t["Ballista Emplacement"] = "Posição de Balista";
            t["Trebuchet Emplacement"] = "Posição de Trabuco";
            t["Cannon Emplacement"] = "Posição de Canhão";
            t["Additional Towers"] = "Torres Adicionais";
            t["Reinforced Walls"] = "Muralhas Reforçadas";
            t["Choreographed Volleys"] = "Salvas Coreografadas";
            t["Royal Index"] = "Índice Real";
            t["Deep Foundations"] = "Fundações Profundas";
            t["Warden's Ledger"] = "Registo do Guardião";
            t["Thessara's Bazaar"] = "Bazar de Thessara";
            t["Runai Outpost"] = "Posto Avançado Runai";
            t["Runai Trade Hub"] = "Entreposto Comercial Runai";
            t["Runai Vault"] = "Cofre Runai";
            t["Runai Siege Workshop"] = "Oficina de Cerco Runai";
            t["Catapult"] = "Catapulta";
            t["Fiendstone Keep"] = "Fortaleza de Fiendstone";
            t["Hunting Lodge"] = "Cabana de Caça";
            t["Logging Station"] = "Posto Madeireiro";
            t["Fiend Foundry"] = "Fundição Fiend";
            t["Totem Tower"] = "Torre-Totem";
            t["Longhouse"] = "Casa Comunal";
            t["Siege Yard"] = "Estaleiro de Cerco";
            t["Alanthor Wall"] = "Muralha Alanthor";
            t["Wall Tower"] = "Torre de Muralha";
            t["Wall Gate"] = "Portão de Muralha";
            t["Watch Tower"] = "Torre de Vigia";
            // 2026-11-18: "Watch Tower" is the Lookout (id Lookout); the
            // Alanthor_Tower is displayed "Battle Tower".
            t["Battle Tower"] = "Torre de Batalha";
            t["Sees far, does not fight"] = "Vê longe, não combate";
            t["A cheap timber lookout every culture can raise in any age. It gives a wide line of sight and nothing else - no attack, no garrison, no levels, and it is not converted at age-up."] =
                "Uma vigia de madeira barata que qualquer cultura pode erguer em qualquer era. Dá uma ampla linha de visão e nada mais - sem ataque, sem guarnição, sem níveis, e não é convertida na subida de era.";
            t["Forge"] = "Forja";
            t["Royal Stable"] = "Estrebaria Real";
            // Decision 55 (2026-11-11): the Farm and the Market (Farm.asset, Market.asset).
            t["Farm"] = "Quinta";
            t["Market"] = "Mercado";
            t["Supplies from the Workers inside it - up to five, nothing when empty"] = "Mantimentos dos Trabalhadores lá dentro - até cinco, nada quando vazia";
            t["Built on your own ground, never on a resource node, at most six per player. Right-click it with Workers selected to put them to work inside; each Worker pays supplies every minute, scaled by how much of the crop ring around the Farm is free of buildings, rough ground and other Farms' fields. Empty sends them back out, and a destroyed Farm sets them down beside it alive."] = "Construída no teu próprio terreno, nunca num nó de recursos, no máximo seis por jogador. Clica com o botão direito com Trabalhadores selecionados para os pôr a trabalhar lá dentro; cada Trabalhador rende mantimentos a cada minuto, na proporção do anel de cultivo à volta da Quinta que está livre de edifícios, terreno difícil e campos de outras Quintas. Esvaziar manda-os sair, e uma Quinta destruída deixa-os vivos ao seu lado.";
            t["Buys iron and veilstone with supplies, at fixed prices"] = "Compra ferro e veilstone com mantimentos, a preços fixos";
            t["One per player. Set how much iron and how much veilstone it buys a minute; it pays supplies for them at a fixed price that never changes with the nodes you hold. When the bank cannot pay, nothing is bought that moment."] = "Um por jogador. Define quanto ferro e quanta veilstone compra por minuto; paga-os em mantimentos a um preço fixo que nunca muda com os nós que tens. Quando o tesouro não pode pagar, nada é comprado nesse momento.";
            t["Stone Ledgers"] = "Registos de Pedra";
            t["Mason's Guild"] = "Guilda dos Pedreiros";
            t["Iron Weapons"] = "Armas de Ferro";
            t["Veilstone Weapons"] = "Armas de Veilstone";
            t["Shard-infused Weapons"] = "Armas Imbuídas de Fragmentos";
            t["Seasoned Infantry"] = "Infantaria Experiente";
            t["Veteran Infantry"] = "Infantaria Veterana";
            t["Elite Infantry"] = "Infantaria de Elite";
            t["Charge"] = "Carga";
            t["Shield Wall"] = "Muralha de Escudos";
            t["Iron-Tipped Arrows"] = "Flechas com Ponta de Ferro";
            t["Veilstone-Tipped Arrows"] = "Flechas com Ponta de Veilstone";
            t["Shard-Tipped Arrows"] = "Flechas com Ponta de Fragmento";
            t["Seasoned Archers"] = "Arqueiros Experientes";
            t["Veteran Archers"] = "Arqueiros Veteranos";
            t["Elite Archers"] = "Arqueiros de Elite";
            t["Arrow Volley"] = "Salva de Flechas";
            t["Deploy Stakes"] = "Colocar Estacas";
            t["Double Shot"] = "Tiro Duplo";
            t["Arrow Shower"] = "Chuva de Flechas";
            t["Shrapnel"] = "Metralha";
            t["Rapid Fire"] = "Fogo Rápido";
            t["Pavise"] = "Pavês";
            t["Charged Shot"] = "Tiro Carregado";
            t["Seasoned Cavalry"] = "Cavalaria Experiente";
            t["Veteran Cavalry"] = "Cavalaria Veterana";
            t["Elite Cavalry"] = "Cavalaria de Elite";
            t["War Horn"] = "Corno de Guerra";
            t["Cleanse"] = "Purificar";
            t["Garrison"] = "Guarnição";
            t["Gate"] = "Portão";
            t["Cleanse Pulse"] = "Pulso Purificador";
            t["Out of the Litharch's reach"] = "Fora do alcance do Litarca";
            t["places a Cleansing Ward that clears cursed ground in a growing circle until it is destroyed"] = "coloca uma Guarda Purificadora que limpa o solo amaldiçoado num círculo crescente até ser destruída";
            t["one strong pulse clears the cursed ground in the circle; leaves no building behind"] = "um pulso forte limpa o solo amaldiçoado no círculo; não deixa nenhum edifício";
            t["Full Gallop"] = "A Todo o Galope";
            t["Iron-Shod Ram"] = "Aríete Ferrado";
            t["Focusing Rings"] = "Anéis de Focagem";
            t["Seasoned Crews"] = "Equipas Experientes";
            t["Veteran Crews"] = "Equipas Veteranas";
            t["Elite Crews"] = "Equipas de Elite";
            t["Ranging Shot"] = "Tiro de Ajuste";
            t["Siege Screens"] = "Anteparos de Cerco";
            t["Iron Plate"] = "Placa de Ferro";
            t["Veilstone Plate"] = "Placa de Veilstone";
            t["Shard Plate"] = "Placa de Fragmentos";
            t["Iron Brigandine"] = "Brigantina de Ferro";
            t["Veilstone Brigandine"] = "Brigantina de Veilstone";
            t["Shard Brigandine"] = "Brigantina de Fragmentos";
            t["Iron Barding"] = "Barda de Ferro";
            t["Veilstone Barding"] = "Barda de Veilstone";
            t["Shard Barding"] = "Barda de Fragmentos";
            t["Iron Plating"] = "Blindagem de Ferro";
            t["Veilstone Plating"] = "Blindagem de Veilstone";
            t["Shard Plating"] = "Blindagem de Fragmentos";
            t["Healing Ward"] = "Guarda Curativa";

            // ============================================================
            // Tech-tree SOs (originally TechTree.json, deleted 2026-10-03) — roles (shared with the building SO assets
            // where the strings are identical)
            // ============================================================
            t["HQ / Research Era"] = "QG / Investigação de Era";
            t["Provides population"] = "Fornece população";
            t["Area resource trickle (no stacking)"] = "Fluxo de recursos em área (não acumula)";
            t["Train infantry — basics at L1, advanced at L2"] = "Treina infantaria — básica no N1, avançada no N2";
            t["Train ranged units — Archer at L1, Crossbowman at L2, Longbowman at L3"] = "Treina unidades de ataque à distância — Arqueiro no N1, Besteiro no N2, Arqueiro de Arco Longo no N3";
            t["Banking (deposit/interest)"] = "Banca (depósito/juros)";
            t["Economy"] = "Economia";
            t["Defense"] = "Defesa";
            t["Utility"] = "Utilidade";
            t["Military Offense"] = "Ofensiva Militar";
            t["Military Training"] = "Treino Militar";
            t["Banking"] = "Banca";
            t["Religion"] = "Religião";
            t["Fortification"] = "Fortificação";
            t["Military"] = "Militar";
            t["Support"] = "Apoio";
            t["Mobile trade HQ / Tariffs / Trains light military"] = "QG comercial móvel / Tarifas / Treina tropas ligeiras";
            t["Trade route node / vision"] = "Nó de rota comercial / visão";
            t["Trade bonus / Caravan spawn"] = "Bónus de comércio / criação de Caravanas";
            t["Banking (tariff synergy)"] = "Banca (sinergia com tarifas)";
            t["Train siege engines"] = "Treina máquinas de cerco";
            t["Fast training, garrison, tower add-ons"] = "Treino rápido, guarnição, torres adicionais";
            t["Upgraded hut; bonus near wildlife"] = "Cabana melhorada; bónus perto de fauna";
            t["Upgraded hut; bonus near trees"] = "Cabana melhorada; bónus perto de árvores";
            t["Defensive tower (arrow fire, detects bloody ground to empower)"] = "Torre defensiva (dispara flechas; deteta chão ensanguentado para se fortalecer)";
            t["Batch-trains melee (5 or 10) with small discount"] = "Treina corpo a corpo em lotes (5 ou 10) com pequeno desconto";
            t["Generates Supplies, global building techs"] = "Gera Mantimentos, tecnologias globais de edifícios";
            t["Compartment boundaries"] = "Limites de compartimentos";
            t["Wall instance upgraded to ranged tower"] = "Troço de muralha melhorado para torre de tiro";
            t["Wall instance upgraded to gate - auto-opens for friendlies"] = "Troço de muralha melhorado para portão - abre automaticamente para aliados";
            t["Defensive tower with long range"] = "Torre defensiva de longo alcance";
            t["Heavy-cavalry trainer (Cataphract)."] = "Treina cavalaria pesada (Catafracto).";

            // ============================================================
            // Tech-tree SOs (originally TechTree.json, deleted 2026-10-03) — tech descriptions
            // ============================================================
            t["Alanthor Guild. Faction-wide: every Gatherer's Hut also generates Iron (+12/min, doubled inside your influence border)."] = "Guilda Alanthor. Para toda a fação: cada Cabana do Recoletor gera também Ferro (+12/min, a dobrar dentro da tua fronteira de influência).";
            t["Alanthor Guild. Raises Gatherer's Hut Iron output to +24/min."] = "Guilda Alanthor. Aumenta a produção de Ferro da Cabana do Recoletor para +24/min.";
            t["Alanthor Guild. Raises Gatherer's Hut Iron output to +42/min."] = "Guilda Alanthor. Aumenta a produção de Ferro da Cabana do Recoletor para +42/min.";
            t["Alanthor Guild. Faction-wide: Gatherer's Huts also generate Veilstone (+6/min)."] = "Guilda Alanthor. Para toda a fação: as Cabanas do Recoletor geram também Veilstone (+6/min).";
            t["Alanthor Guild. Raises Gatherer's Hut Veilstone output to +18/min."] = "Guilda Alanthor. Aumenta a produção de Veilstone da Cabana do Recoletor para +18/min.";
            t["Feraldis Raider Camp. Plunderers carry off 60% more from the players they raid."] = "Acampamento de Salteadores Feraldis. Os Saqueadores levam mais 60% dos jogadores que pilham.";
            t["Feraldis Raider Camp. Raises the Plunderer take to 2.4x."] = "Acampamento de Salteadores Feraldis. Aumenta o saque do Saqueador para 2,4x.";
            t["Feraldis Raider Camp. Raises the Plunderer take to 3.4x."] = "Acampamento de Salteadores Feraldis. Aumenta o saque do Saqueador para 3,4x.";
            t["Feraldis Raider Camp. Plunderers also strip Iron from the players they raid."] = "Acampamento de Salteadores Feraldis. Os Saqueadores roubam também Ferro aos jogadores que pilham.";
            t["Feraldis Raider Camp. Plunderers also strip Veilstone from the players they raid."] = "Acampamento de Salteadores Feraldis. Os Saqueadores roubam também Veilstone aos jogadores que pilham.";
            t["Alanthor Guild. Gatherer's Huts auto-repair after 10s without taking damage (5 HP/s out of combat). (behaviour-by-id)"] = "Guilda Alanthor. As Cabanas do Recoletor reparam-se automaticamente após 10 s sem sofrer dano (5 HP/s fora de combate). (behaviour-by-id)";
            t["Alanthor Guild. Below 50% HP a Gatherer's Hut casts a Slow burst on nearby enemies (-50% speed for 7.5s, 90s cooldown); also speeds up auto-repair (10 HP/s). (behaviour-by-id)"] = "Guilda Alanthor. Abaixo de 50% de HP, a Cabana do Recoletor lança uma onda de Lentidão sobre os inimigos próximos (-50% de velocidade durante 7,5 s, recarga de 90 s); também acelera a autorreparação (10 HP/s). (behaviour-by-id)";
            t["Alanthor Guild. Upgrades the low-HP defensive cast from Slow to Stop (-100% speed for 10s, 90s cooldown); further speeds up auto-repair (20 HP/s). (behaviour-by-id)"] = "Guilda Alanthor. Melhora o lançamento defensivo com HP baixo de Lentidão para Paragem (-100% de velocidade durante 10 s, recarga de 90 s); acelera ainda mais a autorreparação (20 HP/s). (behaviour-by-id)";
            t["Alanthor. Houses fight back: gain an auto-fire arrow attack (12 dmg, range 14). (behaviour-by-id)"] = "Alanthor. As casas defendem-se: ganham um ataque automático de flechas (12 de dano, alcance 14). (behaviour-by-id)";
            t["Better tools: workers raise structures 15 percent faster."] = "Melhores ferramentas: os trabalhadores erguem estruturas 15 por cento mais depressa.";
            t["Tool tier 2 — Alanthor. Workers raise structures 30 percent faster."] = "Ferramentas de nível 2 — Alanthor. Os trabalhadores erguem estruturas 30 por cento mais depressa.";
            t["Tool tier 3 — Alanthor. Workers raise structures 50 percent faster."] = "Ferramentas de nível 3 — Alanthor. Os trabalhadores erguem estruturas 50 por cento mais depressa.";
            t["Tool tier 4 — Alanthor. Workers raise structures 75 percent faster."] = "Ferramentas de nível 4 — Alanthor. Os trabalhadores erguem estruturas 75 por cento mais depressa.";
            t["Alanthor. +30% HP on all your buildings (behaviour-by-id)."] = "Alanthor. +30% de HP em todos os teus edifícios (behaviour-by-id).";
            t["Every Scout gains the Celestar passive: while idle, it periodically reveals a random patch anywhere on the map (behaviour-by-id)."] = "Todos os Batedores ganham a passiva Celestar: quando parados, revelam periodicamente uma zona aleatória em qualquer ponto do mapa (behaviour-by-id).";
            t["Arms your Scouts with blades: Scouts gain a melee attack. Until researched Scouts are vision-only."] = "Arma os teus Batedores com lâminas: os Batedores ganham um ataque corpo a corpo. Até ser investigado, os Batedores servem apenas para visão.";
            t["Standing levies train 15 percent faster at any Barracks."] = "As tropas de leva permanentes treinam 15 por cento mais depressa em qualquer Quartel.";
            t["Knapped stone heads harden the line: melee units gain +2 damage. (Interim faction-wide bump until per-battalion upgrades ship.)"] = "Pontas de pedra lascada endurecem a linha: as unidades corpo a corpo ganham +2 de dano. (Aumento provisório para toda a fação até chegarem as melhorias por batalhão.)";
            t["Weighted stone tips: ranged units gain +2 damage. (Interim faction-wide bump until per-battalion upgrades ship.)"] = "Pontas de pedra pesadas: as unidades de ataque à distância ganham +2 de dano. (Aumento provisório para toda a fação até chegarem as melhorias por batalhão.)";
            t["Improved arrow flight: +15 percent attack range for Archers."] = "Voo de flecha melhorado: +15 por cento de alcance de ataque para os Arqueiros.";
            t["Opens the Vault's second bar."] = "Abre a segunda barra do Cofre.";
            t["Opens the Vault's third bar."] = "Abre a terceira barra do Cofre.";
            t["Opens the Vault's fourth bar."] = "Abre a quarta barra do Cofre.";
            t["A Vault bar may boost iron income."] = "Uma barra do Cofre pode aumentar o rendimento de ferro.";
            t["A Vault bar may boost veilstone income."] = "Uma barra do Cofre pode aumentar o rendimento de veilstone.";
            t["Temple healing aura rises from 1 to 3 percent of Max HP per second."] = "A aura de cura do Templo sobe de 1 para 3 por cento do HP máximo por segundo.";
            t["Litharchs take up arms: gain a melee attack (6 damage every 1.5 seconds)."] = "Os Litharchs pegam em armas: ganham um ataque corpo a corpo (6 de dano a cada 1,5 segundos).";
            t["Temple healing aura rises from 3 to 6 percent of Max HP per second."] = "A aura de cura do Templo sobe de 3 para 6 por cento do HP máximo por segundo.";
            t["Temple healing aura rises from 6 to 15 percent of Max HP per second."] = "A aura de cura do Templo sobe de 6 para 15 por cento do HP máximo por segundo.";
            t["The Keep's auto-fire gains an extra single-target ballista bolt (18 siege damage) each volley."] = "O disparo automático da Fortaleza ganha um virote de balista adicional de alvo único (18 de dano de cerco) por salva.";
            t["The Keep's auto-fire gains an arcing trebuchet shot (36 siege damage, splash) each volley."] = "O disparo automático da Fortaleza ganha um tiro de trabuco em arco (36 de dano de cerco, com área) por salva.";
            t["The Keep's auto-fire strikes two additional targets per volley."] = "O disparo automático da Fortaleza atinge dois alvos adicionais por salva.";
            t["The Keep's hull is reinforced: +20 percent Max HP."] = "A estrutura da Fortaleza é reforçada: +20 por cento de HP máximo.";
            t["Active skill: doubles the fire rate of all Archers for 5 s. 40 s cooldown. Faction-wide, triggered from the Archery Range panel."] = "Competência ativa: duplica a cadência de tiro de todos os Arqueiros durante 5 s. Recarga de 40 s. Para toda a fação, ativada a partir do painel do Campo de Tiro com Arco.";
            t["Sect of Antiquity. All technologies and building upgrades take 30% less time and 10% fewer resources."] = "Seita da Antiguidade. Todas as tecnologias e melhorias de edifícios demoram menos 30% de tempo e custam menos 10% de recursos.";
            t["Sect of Fortitude. Defensive structures cost 20% less and build 30% faster."] = "Seita da Fortitude. As estruturas defensivas custam menos 20% e são construídas 30% mais depressa.";
            t["Sect of Reclamation. Veilstone yields +25%, and every cursed node is harvestable regardless of tier."] = "Seita da Recuperação. O rendimento de Veilstone sobe +25% e todos os nós amaldiçoados podem ser explorados independentemente do nível.";
            t["Weapon tier 2: melee units deal +15% damage."] = "Armas de nível 2: as unidades corpo a corpo causam +15% de dano.";
            t["Weapon tier 3: melee units deal a further +30% damage."] = "Armas de nível 3: as unidades corpo a corpo causam mais +30% de dano.";
            t["+30 HP, +5% speed, +1 damage, +1 defense to all Garrison line infantry."] = "+30 de HP, +5% de velocidade, +1 de dano, +1 de defesa para toda a infantaria de linha da Guarnição.";
            t["+30 HP, +10% speed, +1 damage, +1 defense to all Garrison line infantry."] = "+30 de HP, +10% de velocidade, +1 de dano, +1 de defesa para toda a infantaria de linha da Guarnição.";
            t["+30 HP, +15% speed, +2 damage, +2 defense to all Garrison line infantry."] = "+30 de HP, +15% de velocidade, +2 de dano, +2 de defesa para toda a infantaria de linha da Guarnição.";
            t["Unlocks the Charge passive for Garrison line infantry: the first strike deals +30% damage; recharges after 2 s out of combat."] = "Desbloqueia o passivo Carga para a infantaria de linha da Guarnição: o primeiro golpe causa +30% de dano; recarrega após 2 s fora de combate.";
            t["Unlocks the Shield Wall passive for Garrison line infantry: +30% defense against the first incoming attack while stationary; recharges after 3 s."] = "Desbloqueia o passivo Muralha de Escudos para a infantaria de linha da Guarnição: +30% de defesa contra o primeiro ataque recebido enquanto parada; recarrega após 3 s.";
            t["Arrow tier 2: ranged units deal +15% damage."] = "Flechas de nível 2: as unidades de ataque à distância causam +15% de dano.";
            t["Arrow tier 3: ranged units deal a further +30% damage."] = "Flechas de nível 3: as unidades de ataque à distância causam mais +30% de dano.";
            t["+20 HP, +3 line of sight, +2 attack range to all Archery Range archers."] = "+20 de HP, +3 de linha de visão, +2 de alcance de ataque para todos os arqueiros do Campo de Tiro com Arco.";
            t["+20 HP, +1 damage, +3 line of sight, +2 attack range to all Archery Range archers."] = "+20 de HP, +1 de dano, +3 de linha de visão, +2 de alcance de ataque para todos os arqueiros do Campo de Tiro com Arco.";
            t["+50 HP, +2 damage, +5 line of sight, +3 attack range to all Archery Range archers."] = "+50 de HP, +2 de dano, +5 de linha de visão, +3 de alcance de ataque para todos os arqueiros do Campo de Tiro com Arco.";
            t["-30% attack cooldown for all ranged units."] = "-30% de tempo de recarga de ataque para todas as unidades de ataque à distância.";
            t["Ranged attack cooldown drops to -50% total (stacks multiplicatively with Arrow Volley)."] = "O tempo de recarga do ataque à distância desce para -50% no total (acumula multiplicativamente com Salva de Flechas).";
            t["Unlocks the Deploy Stakes passive for Archery Range archers: +50% defense against the first cavalry charge once stationary for 3 s; recharges on move."] = "Desbloqueia o passivo Colocar Estacas para os arqueiros do Campo de Tiro com Arco: +50% de defesa contra a primeira carga de cavalaria após 3 s parado; recarrega ao mover-se.";
            t["+30 HP, +5% speed, +1 damage, +1 defense to Outriders and Cataphracts."] = "+30 de HP, +5% de velocidade, +1 de dano, +1 de defesa para Ginetes e Catafractos.";
            t["+30 HP, +10% speed, +1 damage, +1 defense to Outriders and Cataphracts."] = "+30 de HP, +10% de velocidade, +1 de dano, +1 de defesa para Ginetes e Catafractos.";
            t["+30 HP, +15% speed, +2 damage, +2 defense to Outriders and Cataphracts."] = "+30 de HP, +15% de velocidade, +2 de dano, +2 de defesa para Ginetes e Catafractos.";
            t["Unlocks the War Horn active for Alanthor cavalry: allied cavalry within 15 m gain +50% damage on their next charge. 20 s window, 60 s cooldown."] = "Desbloqueia o ativo Corno de Guerra para a cavalaria Alanthor: a cavalaria aliada num raio de 15 m ganha +50% de dano na próxima carga. Janela de 20 s, recarga de 60 s.";
            t["Alanthor cavalry that keep moving for 4 s gallop: they take 30% less damage, deal 20% more, ride through enemy units trampling them, and strike in passing without stopping. Also unlocks the Full Gallop active: allied cavalry within 15 m gain +40% move speed for 8 s but cannot attack during the burst. 60 s cooldown."] = "A cavalaria Alanthor que se mantém em movimento durante 4 s entra a galope: sofre menos 30% de dano, causa mais 20%, atravessa as unidades inimigas espezinhando-as e ataca de passagem sem parar. Desbloqueia também o ativo A Todo o Galope: a cavalaria aliada num raio de 15 m ganha +40% de velocidade de movimento durante 8 s, mas não pode atacar durante o efeito. Recarga de 60 s.";
            t["Ballista bolts punch harder: +10 damage."] = "Os virotes da balista atingem com mais força: +10 de dano.";
            t["The ram is iron-shod: +100 HP so it survives the approach."] = "O aríete é ferrado: +100 de HP para sobreviver à aproximação.";
            t["Retuned counterweights: Trebuchet range 38 to 44."] = "Contrapesos afinados: alcance do Trabuco de 38 para 44.";
            t["+40 HP, +2 damage, +1 attack range to every Alanthor siege engine."] = "+40 de HP, +2 de dano, +1 de alcance de ataque para todas as máquinas de cerco Alanthor.";
            t["+40 HP, +3 damage, +2 attack range to every Alanthor siege engine."] = "+40 de HP, +3 de dano, +2 de alcance de ataque para todas as máquinas de cerco Alanthor.";
            t["+60 HP, +5 damage, +3 attack range to every Alanthor siege engine."] = "+60 de HP, +5 de dano, +3 de alcance de ataque para todas as máquinas de cerco Alanthor.";
            t["Unlocks the Ranging Shot active for Alanthor siege engines: after standing still for 3 s the next shot deals +100% damage. 60 s cooldown."] = "Desbloqueia o ativo Tiro de Ajuste para as máquinas de cerco Alanthor: após 3 s parada, o próximo tiro causa +100% de dano. Recarga de 60 s.";
            t["Unlocks the Siege Screens passive for Alanthor siege engines: +50% ranged defense while stationary; lost the moment the engine moves."] = "Desbloqueia o passivo Anteparos de Cerco para as máquinas de cerco Alanthor: +50% de defesa à distância enquanto parada; perde-se assim que a máquina se move.";
            t["Infantry armour tier 1: +1 defense to all melee units."] = "Armadura de infantaria de nível 1: +1 de defesa para todas as unidades corpo a corpo.";
            t["Infantry armour tier 2: +2 defense to all melee units."] = "Armadura de infantaria de nível 2: +2 de defesa para todas as unidades corpo a corpo.";
            t["Infantry armour tier 3: +3 defense to all melee units."] = "Armadura de infantaria de nível 3: +3 de defesa para todas as unidades corpo a corpo.";
            t["Ranged armour tier 1: +1 defense to all ranged units."] = "Armadura de atirador de nível 1: +1 de defesa para todas as unidades de ataque à distância.";
            t["Ranged armour tier 2: +2 defense to all ranged units."] = "Armadura de atirador de nível 2: +2 de defesa para todas as unidades de ataque à distância.";
            t["Ranged armour tier 3: +3 defense to all ranged units."] = "Armadura de atirador de nível 3: +3 de defesa para todas as unidades de ataque à distância.";
            t["Cavalry armour tier 1: +1 defense to all cavalry."] = "Armadura de cavalaria de nível 1: +1 de defesa para toda a cavalaria.";
            t["Cavalry armour tier 2: +2 defense to all cavalry."] = "Armadura de cavalaria de nível 2: +2 de defesa para toda a cavalaria.";
            t["Cavalry armour tier 3: +3 defense to all cavalry."] = "Armadura de cavalaria de nível 3: +3 de defesa para toda a cavalaria.";
            t["Siege armour tier 1: +1 defense to all siege engines."] = "Armadura de cerco de nível 1: +1 de defesa para todas as máquinas de cerco.";
            t["Siege armour tier 2: +2 defense to all siege engines."] = "Armadura de cerco de nível 2: +2 de defesa para todas as máquinas de cerco.";
            t["Siege armour tier 3: +3 defense to all siege engines."] = "Armadura de cerco de nível 3: +3 de defesa para todas as máquinas de cerco.";
            t["Sect of Renewal. Your Litharchs learn to cast the Healing Ward spell: the Litharch plants a small ward that slowly heals nearby allied units until it is destroyed. The ward is fragile: a single blow breaks it. Each Litharch recharges it on its own."] = "Seita da Renovação. Os teus Litarcas aprendem a lançar o feitiço Guarda Curativa: o Litarca planta uma pequena guarda que cura lentamente as unidades aliadas próximas até ser destruída. A guarda é frágil: um único golpe quebra-a. Cada Litarca recarrega-a por si.";

            // ============================================================
            // Tech-tree SOs (originally TechTree.json, deleted 2026-10-03) — effects, description, note
            // ============================================================
            t["Unlocks cultural choice (Runai, Feraldis, Alanthor). Starts 2-minute auto-despawn on all Gatherer's Huts (except Feraldis)."] = "Desbloqueia a escolha de cultura (Runai, Feraldis, Alanthor). Inicia o desaparecimento automático em 2 minutos de todas as Cabanas do Recoletor (exceto Feraldis).";
            t["+15% Supplies from trade routes; +25% if route length > 60u."] = "+15% de Mantimentos das rotas comerciais; +25% se o comprimento da rota for > 60u.";
            t["Reduce pack/unpack time by 40%; Bazaar gains +200 HP while packed."] = "Reduz o tempo de empacotar/desempacotar em 40%; o Bazar ganha +200 de HP enquanto empacotado.";
            t["Trade Hubs spawn 2 uncontrollable escorts with each Caravan. Each active Caravan grants +2 population housing."] = "Os Entrepostos Comerciais criam 2 escoltas incontroláveis com cada Caravana. Cada Caravana ativa concede +2 de alojamento de população.";
            t["Veilstone-Border waves aggro Runai units less often (-20% per tier, stacks to -60% at L3). Runai walks the border lands without provoking them."] = "As vagas da Fronteira de Veilstone atacam unidades Runai com menos frequência (-20% por nível, acumulando até -60% no N3). Os Runai percorrem as terras da fronteira sem as provocar.";
            t["Killing non-military units grants +15 Supplies and +1 Iron per kill to the attacker's owner."] = "Matar unidades não militares concede +15 de Mantimentos e +1 de Ferro por morte ao dono do atacante.";
            t["Each closed wall compartment yields +8 Supplies per 10u² area per minute."] = "Cada compartimento de muralha fechado rende +8 de Mantimentos por 10u² de área por minuto.";
            t["+15% building HP, +20% repair rate."] = "+15% de HP dos edifícios, +20% de velocidade de reparação.";
            t["Choose exactly one culture. Existing buildings re-skin to chosen culture."] = "Escolhe exatamente uma cultura. Os edifícios existentes mudam de aparência para a cultura escolhida.";

            // ============================================================
            // Building SO assets — displayNames not in the old TechTree.json
            // ============================================================
            t["War Totem"] = "Totem de Guerra";
            t["Mine"] = "Mina";
            t["Pasture"] = "Pastagem";

            // ============================================================
            // Building SO assets — roles not in the old TechTree.json
            // ============================================================
            t["HQ / Research Era / Research Economy / Worker upgrades / resource drop-off / Supply generation / Objective"] = "QG / Investigação de Era / Investigação de Economia / Melhorias de Trabalhadores / entrega de recursos / geração de Mantimentos / Objetivo";
            t["Trains Litharchs (healers)"] = "Treina Litharchs (curandeiros)";
            t["Fortified training + supply (Age 0 choice)"] = "Treino fortificado + mantimentos (escolha da Era 0)";
            t["Feraldis territory — plant on a blood pool; drinks blood into Fervor and claims ground"] = "Território Feraldis — planta-se numa poça de sangue; bebe o sangue convertendo-o em Fervor e reclama terreno";
            t["Workerless ore extraction - build next to an iron or veilstone patch"] = "Extração de minério sem trabalhadores - constrói junto a um filão de ferro ou veilstone";
            t["Feraldis cavalry - Raider at L1, War Chariot at L2"] = "Cavalaria Feraldis - Salteador no N1, Carro de Guerra no N2";

            // ============================================================
            // Building SO assets — descriptions
            // ============================================================
            t["Population housing for Age 0 (the 'House'). Each one raises the population cap. Its post-age-up behavior splits per culture."] = "Alojamento de população da Era 0 (a 'Casa'). Cada uma aumenta o limite de população. O seu comportamento após a subida de era varia por cultura.";
            t["Early Age 0 supply generator. Emits a +Supplies aura over a small radius. At age-up it transforms into the culture's signature economy structure (wall anchor / trade wagon / Hunting or Logging station)."] = "Gerador de mantimentos do início da Era 0. Emite uma aura de +Mantimentos num pequeno raio. Ao subir de era, transforma-se na estrutura económica emblemática da cultura (âncora de muralha / carroça de comércio / posto de Caça ou Madeireiro).";
            t["Primary melee training building. Produces Spearmen and researches melee upgrades. Becomes the culture's melee structure (Garrison / Route Guard / Longhouse) at age-up."] = "Principal edifício de treino corpo a corpo. Produz Lanceiros e investiga melhorias corpo a corpo. Torna-se a estrutura corpo a corpo da cultura (Guarnição / Guarda de Rota / Casa Comunal) ao subir de era.";
            t["Ranged training building. Its level unlocks the archer ladder (Archer at L1, Crossbowman at L2, Longbowman at L3) and it researches the volley / fletching techs."] = "Edifício de treino de unidades de ataque à distância. O seu nível desbloqueia a progressão de arqueiros (Arqueiro no N1, Besteiro no N2, Arqueiro de Arco Longo no N3) e investiga as tecnologias de salva / empenamento.";
            t["Early religious building and one of the three Age 0 choice buildings. Trains Litharch healers, slowly heals friendly units in radius, and grants Religion Points on build (Runai +30% heal, Feraldis -30%)."] = "Edifício religioso inicial e um dos três edifícios de escolha da Era 0. Treina Litharchs curandeiros, cura lentamente as unidades amigas no seu raio e concede Pontos de Religião ao ser construído (Runai +30% de cura, Feraldis -30%).";
            t["The Alanthor landmark. Four bars of paid-in resources: a full bar raises the income of the resource it boosts. Withdrawing returns everything and empties every bar."] = "O marco de Alanthor. Quatro barras de recursos pagos: uma barra cheia aumenta o rendimento do recurso que impulsiona. Levantar devolve tudo e esvazia todas as barras.";
            t["Fortified keep and one of the three Age 0 choice buildings. Trains non-religious, non-siege military faster than normal, generates modest Supplies, and fires arrow volleys at attackers (Feraldis +50% HP, Alanthor -50%)."] = "Fortaleza fortificada e um dos três edifícios de escolha da Era 0. Treina militares não religiosos e não de cerco mais depressa do que o normal, gera Mantimentos modestos e dispara salvas de flechas contra os atacantes (Feraldis +50% de HP, Alanthor -50%).";
            t["Works every iron and veilstone node in range with no workers at all. Slower than mining by hand, but it never depletes the ore."] = "Explora todos os nós de ferro e veilstone ao alcance sem nenhum trabalhador. Mais lenta do que minerar à mão, mas nunca esgota o minério.";
            t["Feraldis cavalry house. There is no Royal Stable analogue for Feraldis; all cavalry trains here."] = "Casa da cavalaria Feraldis. Não existe equivalente da Estrebaria Real para os Feraldis; toda a cavalaria treina aqui.";

            // ============================================================
            // Unit SO assets — displayNames
            // (Veilstinger, Godsplinter, Crystalling, Litharch and
            // Feraldis_Berserker are kept as coined/proper names.)
            // ============================================================
            t["Spearman"] = "Lanceiro";
            t["Archer"] = "Arqueiro";
            t["Scout"] = "Batedor";
            t["Swordsman"] = "Espadachim";
            t["Battering Ram"] = "Aríete";
            t["Ballista"] = "Balista";
            t["Cannon"] = "Canhão";
            t["King Lexor"] = "Rei Lexor";
            t["Outrider"] = "Ginete";
            t["Ledger"] = "Escrivão";
            t["Alanthor_Crossbowman"] = "Alanthor_Besteiro";
            t["Alanthor_Cataphract"] = "Alanthor_Catafracto";
            t["Runai_Spearman"] = "Runai_Lanceiro";
            t["Runai_Skirmisher"] = "Runai_Escaramuçador";
            t["Runai_Raider"] = "Runai_Salteador";
            t["Runai_Acolyte"] = "Runai_Acólito";
            t["Runai_Caravan"] = "Runai_Caravana";
            t["Raider"] = "Salteador";
            t["Plunderer"] = "Saqueador";
            t["Bloodletter"] = "Sangrador";
            t["Suicidal"] = "Suicida";
            t["Firethrower"] = "Lançador de Fogo";
            t["Axe Thrower"] = "Lançador de Machados";
            t["War Chariot"] = "Carro de Guerra";
            t["Feraldis_WarboarRider"] = "Feraldis_CavaleiroDeJavali";
            t["Feraldis_SiegeRam"] = "Feraldis_AríeteDeCerco";
            t["Feraldis_Iconoclast"] = "Feraldis_Iconoclasta";

            // ============================================================
            // LoadingTips.json — all 52 tips
            // ============================================================
            t["Nobody gathers. Your income comes from the territory you hold, and a node pays more with an extractor built on it."] = "Ninguém recolhe. O teu rendimento vem do território que dominas, e um nó rende mais com um extrator construído nele.";
            t["Nodes run dry. Watch the bar over each one, and claim new ground before your income runs out."] = "Os nós esgotam-se. Vigia a barra sobre cada um e conquista terreno novo antes que o rendimento acabe.";
            t["A spent iron Mine keeps paying a little. A spent Gatherer's Hut pays nothing, so move on to fresh nodes."] = "Uma Mina de ferro esgotada continua a render um pouco. Uma Cabana do Recoletor esgotada não rende nada: avança para nós novos.";
            t["Workers only build and repair. When they finish, they move on by themselves to unfinished buildings they can see."] = "Os Trabalhadores só constroem e reparam. Ao terminar, seguem sozinhos para os edifícios inacabados que conseguem ver.";
            t["Press B, or click Idle under your housing, to jump to the next idle Worker."] = "Prime B, ou clica em Inativos por baixo da habitação, para saltar para o próximo Trabalhador parado.";
            t["A new building starts as a white plan only you can see. It becomes a real site when a Worker breaks ground."] = "Um edifício novo começa como um plano branco que só tu vês. Torna-se uma obra real quando um Trabalhador começa a construir.";
            t["Delete cancels a plan or a site for a full refund. On a finished building, it demolishes it."] = "Delete cancela um plano ou uma obra com reembolso total. Num edifício acabado, demole-o.";
            t["Shift+click while placing to queue several buildings for the selected Workers. The mouse wheel rotates them."] = "Shift+clique ao colocar para pôr vários edifícios na fila dos Trabalhadores selecionados. A roda do rato roda-os.";
            t["Click a red building ghost to find out why it can't go there."] = "Clica num edifício fantasma vermelho para saberes porque não pode ficar ali.";
            t["You can only build on ground you own, and everything in a territory collapses if you lose it."] = "Só podes construir em terreno teu, e tudo num território desaba se o perderes.";
            t["Building levels count for your whole faction: level up one Barracks and every Barracks has that level, even new ones."] = "Os níveis dos edifícios valem para toda a fação: sobe de nível um Quartel e todos os Quartéis ficam nesse nível, até os novos.";
            t["Press and drag to draw a wall. Go back over the line to erase it; start or end on a hub to join two walls."] = "Clica e arrasta para desenhar uma muralha. Volta atrás sobre a linha para a apagar; começa ou acaba num pilar para unir duas muralhas.";
            t["Hover a resource in the bottom-left panel to see where every part of its income comes from."] = "Passa o rato sobre um recurso no painel inferior esquerdo para veres de onde vem cada parte do seu rendimento.";
            t["At age-up the Shelter becomes the Fortress, your Age 0 units become Alanthor units, and each building's first level is free."] = "Ao avançar de era, o Abrigo torna-se a Fortaleza, as unidades da Era 0 tornam-se unidades Alanthor e o primeiro nível de cada edifício é grátis.";
            t["Right-click a Farm with Workers to put them to work inside. A Farm that isn't full slowly gains a Worker of its own."] = "Clica com o botão direito numa Quinta com Trabalhadores para os pôr a trabalhar lá dentro. Uma Quinta que não está cheia ganha devagar um Trabalhador seu.";
            t["The Market trades supplies and iron for veilstone. Every player shares its prices: buying raises them, selling lowers them."] = "O Mercado troca mantimentos e ferro por veilstone. Todos os jogadores partilham os preços: comprar sobe-os, vender desce-os.";
            t["A Vault bar stores iron or veilstone, whichever you pay in first. Every fifth of a bar you fill pays you a trickle of it."] = "Uma barra do Cofre guarda ferro ou veilstone, o que pagares primeiro. Cada quinto de barra que encheres rende-te um pouco desse recurso.";
            t["Right-click your Shielded Wall with foot soldiers to send them up onto the wall-walk."] = "Clica com o botão direito na tua Muralha Blindada com soldados a pé para os mandar subir ao adarve.";
            t["Right-click a Battle Tower with foot soldiers to garrison it."] = "Clica com o botão direito numa Torre de Batalha com soldados a pé para a guarnecer.";
            t["Select your Fortress or a tower and right-click an enemy to focus its fire on that target."] = "Seleciona a tua Fortaleza ou uma torre e clica com o botão direito num inimigo para concentrar o fogo nesse alvo.";
            t["Field Intelligence, researched at the Fortress, marks every enemy in the territories where your soldiers stand."] = "A Informação de Campo, investigada na Fortaleza, assinala todos os inimigos nos territórios onde os teus soldados estão.";
            t["Soldiers standing in a territory fill its ownership meter. When rivals are there too, the stronger side pushes it their way."] = "Os soldados num território enchem o seu medidor de posse. Se houver rivais lá também, o lado mais forte puxa-o para si.";
            t["After age-up you can claim outward, but only into territory that borders ground connected to your Fortress."] = "Depois de avançar de era podes expandir-te, mas só para territórios que fazem fronteira com terreno ligado à tua Fortaleza.";
            t["Ground you hold stays yours unless the curse holds two or more of its nodes."] = "O terreno que dominas continua teu, a não ser que a maldição domine dois ou mais dos seus nós.";
            t["Buildings on cursed ground slowly rot. Clear the curse before you build there."] = "Os edifícios em terreno amaldiçoado apodrecem devagar. Limpa a maldição antes de construíres lá.";
            t["A Litharch's Cleanse plants a Cleansing Ward that pushes the curse back with every pulse. Curse units attack wards first."] = "A Purificação de um Litharch planta uma Guarda Purificadora que faz recuar a maldição a cada pulso. As unidades da maldição atacam primeiro as guardas.";
            t["Clearing cursed ground and winning fights both earn religion points. Kills of curse units pay the most, and the last hit gets the points."] = "Limpar terreno amaldiçoado e vencer combates dão pontos de religião. Matar unidades da maldição dá mais, e os pontos vão para quem dá o último golpe.";
            t["The alarm horn sounds only when an enemy strikes. Buildings rotting on cursed ground make no sound."] = "A trompa de alarme só soa quando um inimigo ataca. Os edifícios a apodrecer em terreno amaldiçoado não fazem som.";
            t["Once you've aged up and built a Temple of Ridan, press R to open the religion menu."] = "Depois de avançar de era e construir um Templo de Ridan, prime R para abrir o menu de religião.";
            t["Cast powers from the column on the left edge, or with F1 to F6. A power flashes when it's ready."] = "Lança poderes a partir da coluna na margem esquerda, ou com F1 a F6. Um poder pisca quando está pronto.";
            t["Each Litharch serves one adopted sect for life and gains that sect's ward. Choose carefully: it can't be changed."] = "Cada Litharch serve uma seita adotada para toda a vida e ganha a guarda dessa seita. Escolhe bem: não se pode mudar.";
            t["G, D and H set the stance. Aggressive chases what it sees, Standard returns fire without chasing, Defensive never acts on its own."] = "G, D e H definem a postura. Agressiva persegue o que vê, Padrão responde ao fogo sem perseguir, Defensiva nunca age por si.";
            t["Right-drag on the ground to set where an army stands and which way it faces. A longer drag makes the ranks thinner and deeper."] = "Arrasta com o botão direito no chão para definir onde um exército fica e para onde está virado. Um arrasto mais longo faz fileiras mais finas e fundas.";
            t["Shift+right-click queues orders. Units on queued moves hold their fire, so queue an attack-move if the route should fight."] = "Shift+clique direito põe ordens em fila. Unidades em movimentos da fila não disparam, por isso põe um ataque-movimento se o caminho for de combate.";
            t["The small switch under a skill: lit, your units use it by themselves. Click the skill to use it now."] = "O pequeno interruptor por baixo de uma perícia: aceso, as unidades usam-na sozinhas. Clica na perícia para a usar já.";
            t["Only siege engines can damage walls. Melee soldiers throw torches at every other building, the Fortress included."] = "Só as máquinas de cerco danificam muralhas. Os soldados corpo a corpo atiram tochas a todos os outros edifícios, incluindo a Fortaleza.";
            t["With Fire Arrows researched, Archers and Longbowmen hit buildings as hard as siege does."] = "Com Flechas de Fogo investigadas, os Arqueiros e os Arqueiros de Arco Longo atingem edifícios com a força do cerco.";
            t["Spearmen can't be trampled. A galloping rider who reaches one stops at once and takes heavy damage back."] = "Os Lanceiros não podem ser atropelados. Um cavaleiro a galope que chega a um para logo e sofre muito dano de volta.";
            t["Stakes hurt whoever runs into them, and the faster they're moving the more it hurts. Bad news for cavalry."] = "As estacas ferem quem corre contra elas, e quanto mais depressa, mais dói. Más notícias para a cavalaria.";
            t["Press X to cycle your army's formation: Box, Line, Wedge, Staggered."] = "Prime X para alternar a formação do exército: Bloco, Linha, Cunha, Escalonada.";
            t["Cliffs can't be climbed. Ramps are the chokepoints, and archers above a ramp hold the way up."] = "As falésias não se escalam. As rampas são os pontos de estrangulamento, e arqueiros acima de uma rampa guardam a subida.";
            t["Enemy buildings show as you last saw them. Send a Scout to find out what's really there now."] = "Os edifícios inimigos aparecem como os viste pela última vez. Envia um Batedor para saberes o que lá está agora.";
            t["M selects all your soldiers, L your nearest Litharch, and F keeps the camera on what you've selected."] = "M seleciona todos os teus soldados, L o Litharch mais próximo, e F mantém a câmara no que tens selecionado.";
            t["Use the ping buttons by the minimap to mark a spot for your team: look here, attack here or defend here."] = "Usa os botões de sinal junto ao minimapa para marcar um ponto para a tua equipa: olhem aqui, ataquem aqui ou defendam aqui.";
            t["If your Fortress, Temple, landmark and every sect building are down, you're out. While one stands, the others can be rebuilt from their rubble."] = "Se a tua Fortaleza, o Templo, o monumento-símbolo e todos os edifícios de seita caírem, estás fora. Enquanto um estiver de pé, os outros podem ser reconstruídos a partir dos escombros.";
            t["Only a hero can carry the Shardroot. The curse hunts whoever holds it, and a bearer killed while carrying it explodes."] = "Só um herói pode levar a Shardroot. A maldição caça quem a tem, e um portador morto com ela explode.";
            t["Stow the Shardroot in your Temple to start a countdown to victory that every player can see."] = "Guarda a Shardroot no teu Templo para iniciar uma contagem para a vitória que todos os jogadores veem.";
            t["Hold every Sanctum to start a countdown to victory. On maps with three or more, all but one is enough."] = "Domina todos os Santuários para iniciar uma contagem para a vitória. Em mapas com três ou mais, basta todos menos um.";
            t["Explore a monument's ruins once for a random blessing. One monument reveals where the Shardroot lies hidden."] = "Explora uma vez as ruínas de um monumento para uma bênção ao acaso. Um monumento revela onde a Shardroot está escondida.";
            t["A fallen hero can be trained again and returns at the same level, though a higher level costs more to bring back."] = "Um herói caído pode ser treinado de novo e volta com o mesmo nível, mas um nível mais alto custa mais a trazer de volta.";
            t["After a match, open the Game Review to see standings, charts, and how the map and the curse changed over time."] = "Depois da partida, abre a Revisão da Partida para veres classificações, gráficos e como o mapa e a maldição mudaram ao longo do tempo.";
            t["The Field Guide in the pause menu has the rules in short pages, and the tech tree."] = "O Guia de Campo, no menu de pausa, tem as regras em páginas curtas e a árvore tecnológica.";

            // ============================================================
            // Map infos — display names, size tags, descriptions
            // (Yiel Lymwérra is a proper name; Sundered Crown has an
            // empty description.)
            // ============================================================
            t["Test Map"] = "Mapa de Teste";
            t["OPEN"] = "ABERTO";
            t["SMALL"] = "PEQUENO";
            t["SMALL / OPEN"] = "PEQUENO / ABERTO";
            t["LARGE / 3v3"] = "GRANDE / 3v3";
            t["The old proving grounds of the border marches. Open ground with iron and veilstone scattered wide — expand quickly or be out-mustered."] = "Os antigos campos de prova das marcas da fronteira. Terreno aberto com ferro e veilstone dispersos por toda a parte — expande depressa ou serás ultrapassado em forças.";
            t["Development test map — a small two-warband proving field for exercising game systems."] = "Mapa de teste de desenvolvimento — um pequeno campo de prova para dois bandos de guerra, para exercitar os sistemas do jogo.";
            t["Three warbands to a shore, split by a river nothing fords. Two stone spans are the only way over, and a well stands at each of the four bridgeheads — cross through the blight, or break the well first. Home ground is rich and safe; the river is not."] = "Três bandos de guerra em cada margem, separados por um rio que nada consegue vadear. Duas pontes de pedra são a única travessia, e um poço ergue-se em cada uma das quatro cabeças de ponte — atravessa pela praga ou destrói primeiro o poço. O terreno de casa é rico e seguro; o rio não.";
            t["A duel across 128 m of open ground. Home holds barely enough to open with; the north and south wings hold everything else, and sit exactly as far from you as from your enemy. One well stands on the mesa in the middle — the map's only objective."] = "Um duelo ao longo de 128 m de terreno aberto. A base mal tem o suficiente para começar; as alas norte e sul guardam tudo o resto e ficam exatamente à mesma distância de ti e do teu inimigo. Um poço ergue-se na meseta ao centro — o único objetivo do mapa.";

            // ============================================================
            // Scenario infos — display names and descriptions
            // ============================================================
            t["Scenario A"] = "Cenário A";
            t["Scenario B"] = "Cenário B";
            t["Scenario C"] = "Cenário C";
            t["Scenario A — placeholder.\n\nReplace this description and the thumbnail (ScenarioA.jpg), and build out ScenarioA.unity. Fields live in ScenarioA.asset."] = "Cenário A — provisório.\n\nSubstitui esta descrição e a miniatura (ScenarioA.jpg) e constrói o ScenarioA.unity. Os campos estão em ScenarioA.asset.";
            t["Scenario B — placeholder.\n\nReplace this description and the thumbnail (ScenarioB.jpg), and build out ScenarioB.unity. Fields live in ScenarioB.asset."] = "Cenário B — provisório.\n\nSubstitui esta descrição e a miniatura (ScenarioB.jpg) e constrói o ScenarioB.unity. Os campos estão em ScenarioB.asset.";
            t["Scenario C — placeholder.\n\nReplace this description and the thumbnail (ScenarioC.jpg), and build out ScenarioC.unity. Fields live in ScenarioC.asset."] = "Cenário C — provisório.\n\nSubstitui esta descrição e a miniatura (ScenarioC.jpg) e constrói o ScenarioC.unity. Os campos estão em ScenarioC.asset.";
        }
    }
}
