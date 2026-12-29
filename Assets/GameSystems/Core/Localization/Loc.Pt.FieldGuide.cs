// Loc.Pt.FieldGuide.cs
// European Portuguese for the Field Guide (UI/Ingame/FieldGuide). Keys are the
// English source strings, as everywhere (Loc.Portuguese.cs). Names of units,
// buildings, technologies, sects and powers come from the other tables.

using System.Collections.Generic;

namespace TheWaningBorder.Core.Localization
{
    public static partial class Loc
    {
        private static void AddFieldGuide(Dictionary<string, string> t)
        {
            t["The rules of the game in short pages, and the tech tree."] = "As regras do jogo em páginas curtas, e a árvore tecnológica.";

            // ── Chapters ──────────────────────────────────────────────────
            t["Controls"] = "Controlos";
            t["Army"] = "Exército";
            t["Heroes and victory"] = "Heróis e vitória";
            t["Tech tree"] = "Árvore tecnológica";

            // ── Keys ──────────────────────────────────────────────────────
            t["Arrow keys"] = "Setas";
            t["Left click"] = "Clique esquerdo";
            t["Right click"] = "Clique direito";
            t["Middle button"] = "Botão do meio";
            t["Wheel"] = "Roda";
            t["Minimap"] = "Minimapa";
            t["Drag"] = "Arrastar";
            t["Right drag"] = "Arrastar à direita";
            t["Double click"] = "Duplo clique";

            // ── Controls ──────────────────────────────────────────────────
            t["Looking and selecting"] = "Olhar e selecionar";
            t["Everything starts with looking and clicking."] = "Tudo começa por olhar e clicar.";
            t["Move the view. The edge of the screen does the same."] = "Deslocam a vista. A borda do ecrã faz o mesmo.";
            t["Hold it, and drag the view."] = "Mantém-no premido e arrasta a vista.";
            t["Nearer and farther. With Ctrl it turns the view."] = "Aproxima e afasta. Com Ctrl, roda a vista.";
            t["Click it to go there."] = "Clica nele para ires até lá.";
            t["Keep the view on the selected unit, on or off."] = "Liga ou desliga a vista a seguir a unidade selecionada.";
            t["All your soldiers, wherever they are."] = "Todos os teus soldados, estejam onde estiverem.";
            t["One unit, or one building."] = "Uma unidade ou um edifício.";
            t["Everyone in the box: soldiers before Workers, units before buildings."] = "Todos os que estão na caixa: soldados antes de Trabalhadores, unidades antes de edifícios.";
            t["Every unit of that kind on the screen. With Ctrl, on the whole map."] = "Todas as unidades desse tipo no ecrã. Com Ctrl, no mapa inteiro.";
            t["Save what is selected as a group."] = "Guarda o que está selecionado como um grupo.";
            t["Call the group. Pressed twice, the view goes there too."] = "Chama o grupo. Premido duas vezes, a vista também vai até lá.";
            t["The next Worker with nothing to do."] = "O próximo Trabalhador sem nada para fazer.";

            t["Giving orders"] = "Dar ordens";
            t["A right click does what makes sense for what you point at."] = "O clique direito faz o que faz sentido para aquilo que apontas.";
            t["Move, attack, repair, heal or go inside."] = "Mover, atacar, reparar, curar ou entrar.";
            t["Put the order at the end of the queue."] = "Põe a ordem no fim da fila.";
            t["Attack-move: fight whatever stands in the way."] = "Avançar a atacar: lutar com tudo o que estiver no caminho.";
            t["Patrol to that place and back."] = "Patrulhar até lá e voltar.";
            t["Turn the army the way you drag. A longer drag makes it narrower and deeper."] = "Vira o exército para onde arrastas. Quanto mais longe, mais estreito e fundo fica.";
            t["The next formation: box, line, wedge, staggered."] = "A formação seguinte: quadrado, linha, cunha, intercalada.";
            t["Aggressive: goes for what it sees, then walks back to its post."] = "Agressiva: vai atrás do que vê e depois volta ao seu posto.";
            t["Standard: hits back, and never follows."] = "Padrão: responde aos golpes e nunca persegue.";
            t["Defensive: does nothing by itself, not even hit back."] = "Defensiva: não faz nada por si, nem sequer responde aos golpes.";
            t["Stop."] = "Parar.";
            t["Plan orders first, then carry them out together with {0}."] = "Planeia primeiro as ordens e cumpre-as todas juntas com {0}.";
            t["Cancel a plan, demolish a building, or kill the selected units."] = "Cancela um plano, demole um edifício ou mata as unidades selecionadas.";
            t["A unit you send somewhere does not stop to fight on its way. Use attack-move when it should."] = "Uma unidade que mandas para algum lado não se detém para lutar pelo caminho. Usa avançar a atacar quando o deva fazer.";

            t["The panel at the bottom"] = "O painel em baixo";
            t["What lies flat is to be read. What is sunk into the panel is to be pressed."] = "O que está liso é para ler. O que está cavado no painel é para premir.";
            t["Who is selected"] = "Quem está selecionado";
            t["Health, attack, range, armour. Green is better than what the unit was trained with, red is worse."] = "Vida, ataque, alcance, armadura. A verde está melhor do que quando a unidade foi treinada, a vermelho está pior.";
            t["What it can do"] = "O que pode fazer";
            t["A unit's skills, a building's units and research, a Worker's buildings."] = "As perícias de uma unidade, as unidades e a investigação de um edifício, os edifícios de um Trabalhador.";
            t["What everyone obeys"] = "Ao que todos obedecem";
            t["Orders, formation and stance. The one in use is lit and named."] = "Ordens, formação e postura. A que está em uso tem luz e nome.";
            t["The dark dial"] = "O mostrador escuro";
            t["A skill that was used goes dark, and clears as it recharges."] = "Uma perícia usada escurece e vai clareando à medida que recarrega.";
            t["The small switch"] = "O pequeno interruptor";
            t["Lit, your units use the skill by themselves. Click it, or right-click the skill, to change that."] = "Aceso, as tuas unidades usam a perícia sozinhas. Clica nele, ou clica na perícia com o botão direito, para mudar.";
            t["The line in the edge"] = "A linha na borda";
            t["It is your colour. The metal round it is your culture's."] = "É a tua cor. O metal à volta é o da tua cultura.";

            // ── Economy ───────────────────────────────────────────────────
            t["What everything costs"] = "Quanto custa tudo";
            t["Three resources pay for your side, and a fourth for your sects."] = "Três recursos pagam o teu lado, e um quarto as tuas seitas.";
            t["From the Fortress, from supply nodes and from the huts on them. Almost everything costs some."] = "Da Fortaleza, dos nós de mantimentos e das cabanas em cima deles. Quase tudo os gasta.";
            t["From iron nodes and the Mines on them. For soldiers, engines and their weapons."] = "Dos nós de ferro e das Minas em cima deles. Para soldados, engenhos e as suas armas.";
            t["From outcrops and the Veilstone Mines on them, the richest of them under the curse. For elite soldiers, siege and the best research."] = "Dos afloramentos e das Minas de Veilstone em cima deles, os mais ricos debaixo da maldição. Para soldados de elite, cerco e a melhor investigação.";
            t["From fighting the curse, from monuments and Sanctums. Earning them makes your sects grow, and they pay for sect soldiers and heroes."] = "De lutar contra a maldição, dos monumentos e dos Santuários. Ganhá-los faz crescer as tuas seitas, e eles pagam os soldados e os heróis das seitas.";
            t["Point at a resource in the lower left corner to see where every part of it comes from."] = "Aponta para um recurso no canto inferior esquerdo para veres de onde vem cada parte.";

            t["Nobody gathers"] = "Ninguém recolhe";
            t["The ground you hold pays you. Nothing has to be carried."] = "O terreno que seguras paga-te. Não é preciso carregar nada.";
            t["Hold the ground"] = "Segura o terreno";
            t["Every node in your territory pays a little by itself."] = "Cada nó no teu território paga um pouco por si só.";
            t["Build on the node"] = "Constrói sobre o nó";
            t["A Gatherer's Hut or a Mine on it pays far more, and locks the territory."] = "Uma Cabana do Recoletor ou uma Mina em cima dele paga muito mais e tranca o território.";
            t["Raise the level"] = "Sobe o nível";
            t["One level-up counts for every building of that kind."] = "Uma subida de nível vale para todos os edifícios desse tipo.";
            t["Watch what is left"] = "Vê o que resta";
            t["Every node runs dry one day. The bar over it shows what it still holds."] = "Todos os nós se esgotam um dia. A barra por cima mostra o que ainda têm.";
            t["Pure, normal and poor"] = "Puro, normal e pobre";
            t["A pure node pays more and holds more. Those at home are all pure."] = "Um nó puro paga mais e tem mais. Os de casa são todos puros.";
            t["When a node is empty"] = "Quando um nó se esgota";
            t["Its Mine pays a small share from then on, and its hut nothing. Any other building on it collapses."] = "A sua Mina passa a pagar uma pequena parte, e a sua cabana nada. Qualquer outro edifício em cima dele desaba.";

            t["Workers and plans"] = "Trabalhadores e planos";
            t["Workers build and repair, and nothing else. You pay when you order."] = "Os Trabalhadores constroem e reparam, e nada mais. Pagas quando dás a ordem.";
            t["Plan"] = "Plano";
            t["White, and only you can see it."] = "Branco, e só tu o vês.";
            t["Site"] = "Obra";
            t["A Worker breaks ground. Now everyone can see it, and attack it."] = "Um Trabalhador começa a obra. Agora todos a podem ver e atacar.";
            t["Finished, and at work."] = "Terminado e a trabalhar.";
            t["Several in a row"] = "Vários de seguida";
            t["Hold Shift while you place them."] = "Mantém Shift premido enquanto os colocas.";
            t["If you change your mind"] = "Se mudares de ideias";
            t["Delete gives back the whole price of a plan or a site."] = "Delete devolve o preço inteiro de um plano ou de uma obra.";
            t["Only on your own ground"] = "Só no teu terreno";
            t["You build in territory you own, and nowhere else."] = "Constróis em território teu e em mais lado nenhum.";
            t["A Worker sent elsewhere"] = "Um Trabalhador mandado para outro lado";
            t["It gives up its plans, and you get their price back."] = "Desiste dos seus planos, e recebes o preço de volta.";
            t["More hands"] = "Mais mãos";
            t["Several Workers on one site finish it sooner."] = "Vários Trabalhadores numa obra acabam-na mais depressa.";
            t["Room for more"] = "Lugar para mais";
            t["Huts and the Fortress raise the limit of your population."] = "As Cabanas e a Fortaleza aumentam o limite da tua população.";

            t["Farm, Market and Vault"] = "Quinta, Mercado e Cofre";
            t["What Alanthor lives on when the nodes run dry."] = "Do que vive Alanthor quando os nós se esgotam.";
            t["Right-click it with Workers to send them inside: each one there pays supplies. The more free ground around it, the more they bring."] = "Clica nela com o botão direito com Trabalhadores para os mandares entrar: cada um lá dentro paga mantimentos. Quanto mais terreno livre à volta, mais rendem.";
            t["Trades supplies and iron for veilstone. Every player shares its prices: buying raises them, selling lowers them."] = "Troca mantimentos e ferro por Veilstone. Os preços são os mesmos para todos os jogadores: comprar fá-los subir, vender fá-los descer.";
            t["Fill a bar with iron or with veilstone. Every fifth of it that is full pays you every minute."] = "Enche uma barra de ferro ou de Veilstone. Cada quinto que estiver cheio paga-te a cada minuto.";
            t["A Farm grows its own hands"] = "Uma Quinta cria as suas próprias mãos";
            t["One that is not full raises a new Worker inside now and then."] = "Uma que não esteja cheia cria um Trabalhador novo lá dentro de vez em quando.";
            t["One of each"] = "Um de cada";
            t["A player has a single Market and a single Vault."] = "Cada jogador tem um só Mercado e um só Cofre.";

            // ── Army ──────────────────────────────────────────────────────
            t["Who beats whom"] = "Quem vence quem";
            t["Every kind of soldier is made to beat another."] = "Cada tipo de soldado é feito para vencer outro.";
            t["Spears"] = "Lanças";
            t["Riders"] = "Cavaleiros";
            t["Archers"] = "Arqueiros";
            t["Each arrow points at the one who loses."] = "Cada seta aponta para quem perde.";
            t["Spears stop riders"] = "As lanças travam os cavaleiros";
            t["Cheap, and always worth having. A gallop ends at their points."] = "Baratas, e vale sempre a pena tê-las. Um galope acaba nas suas pontas.";
            t["Riders run down archers"] = "Os cavaleiros atropelam os arqueiros";
            t["They are among them before the second volley."] = "Estão no meio deles antes da segunda salva.";
            t["Archers thin out foot soldiers"] = "Os arqueiros desbastam a infantaria";
            t["The more of them shoot, the fewer arrive."] = "Quantos mais disparam, menos chegam.";
            t["Crossbows pierce armour"] = "As bestas furam a armadura";
            t["For heavy infantry and for heavy riders."] = "Para a infantaria pesada e para os cavaleiros pesados.";
            t["Siege breaks walls"] = "O cerco parte muralhas";
            t["Nothing else can. And soldiers break siege."] = "Mais nada consegue. E os soldados partem o cerco.";
            t["Point at a unit's attack in the panel at the bottom to read what it is good against."] = "Aponta para o ataque de uma unidade, no painel em baixo, para leres contra quem é boa.";

            t["How a fight is decided"] = "Como se decide um combate";
            t["Damage less armour, plus the bonus. The rest is where you stand."] = "Dano menos armadura, mais o bónus. O resto é onde estás.";
            t["Armour"] = "Armadura";
            t["It is taken off every blow. Light weapons barely scratch heavy armour."] = "É descontada em cada golpe. As armas leves mal arranham uma armadura pesada.";
            t["Bonus"] = "Bónus";
            t["Extra damage against one kind of enemy. Armour does not stop it."] = "Dano a mais contra um tipo de inimigo. A armadura não o trava.";
            t["High ground"] = "Terreno alto";
            t["Whoever stands higher hits harder; whoever stands lower, less."] = "Quem está mais alto bate mais; quem está mais baixo, menos.";
            t["Flanks"] = "Flancos";
            t["A blow from the side or from behind does more."] = "Um golpe de lado ou por trás dói mais.";
            t["On a wall"] = "Em cima da muralha";
            t["Men on a wall-walk hit harder and have more armour."] = "Quem está no adarve bate mais e tem mais armadura.";
            t["Blades in front, bows behind, all at the pace of the slowest."] = "As lâminas à frente, os arcos atrás, todos ao passo do mais lento.";
            t["Soldiers burn buildings with torches. Walls fall only to siege."] = "Os soldados queimam edifícios com tochas. As muralhas só caem com cerco.";

            t["Levels and research"] = "Níveis e investigação";
            t["What makes an army better."] = "O que torna um exército melhor.";
            t["The level of a building"] = "O nível de um edifício";
            t["Up to three. One level-up raises every building of that kind, and opens units and research."] = "Até três. Uma subida vale para todos os edifícios desse tipo e abre unidades e investigação.";
            t["For good, and for every unit it names: those you have and those still to come."] = "Para sempre, e para todas as unidades que nomeia: as que tens e as que ainda vierem.";
            t["Heroes"] = "Heróis";
            t["The only units that grow by fighting."] = "As únicas unidades que crescem a lutar.";
            t["The first level is free"] = "O primeiro nível é grátis";
            t["Every building gets it at age-up, and so does each one you build later."] = "Todos os edifícios o recebem na subida de era, e também os que construíres depois.";
            t["Some research gives a unit a skill of its own. It stands in the middle of the panel at the bottom."] = "Alguma investigação dá a uma unidade uma perícia sua. Aparece no meio do painel em baixo.";

            t["What you can see"] = "O que consegues ver";
            t["You know only what someone of yours has seen."] = "Só sabes o que algum dos teus viu.";
            t["None of yours has ever seen it."] = "Nenhum dos teus alguma vez o viu.";
            t["Grey"] = "Cinzento";
            t["You remember the ground, and the buildings as you last saw them."] = "Lembras-te do terreno, e dos edifícios como os viste pela última vez.";
            t["Clear"] = "Claro";
            t["Seen now. Only here do enemies show, and only here can you aim a power."] = "Visto agora. Só aqui aparecem inimigos, e só aqui podes apontar um poder.";
            t["Scouts"] = "Batedores";
            t["They see far, and take no ground."] = "Veem longe e não tomam terreno.";
            t["Cheap, and open to every culture from the first minute. It only looks, until Alanthor upgrade it into a Battle Tower."] = "Barata, e aberta a todas as culturas desde o primeiro minuto. Só vigia, até Alanthor a melhorar para uma Torre de Batalha.";
            t["A shot gives the archer away"] = "Um tiro denuncia o arqueiro";
            t["When one of yours is hit, you see for a moment who shot."] = "Quando um dos teus é atingido, vês por um momento quem disparou.";
            t["Late research at the Fortress. It marks every enemy in the territories where your soldiers stand."] = "Investigação tardia na Fortaleza. Assinala todos os inimigos nos territórios onde estão os teus soldados.";

            // ── Culture ───────────────────────────────────────────────────
            t["A building opens the next age"] = "Um edifício abre a era seguinte";
            t["Everyone begins in Age 0, with the same buildings and the same people."] = "Todos começam na Era 0, com os mesmos edifícios e a mesma gente.";
            t["Build a landmark"] = "Constrói um marco";
            t["Each culture has one of its own. The one you build decides which culture you are, for good."] = "Cada cultura tem o seu. O que construíres decide que cultura és, para sempre.";
            t["Guard the site"] = "Guarda a obra";
            t["Nothing changes until it stands, and everyone can see it rise."] = "Nada muda até estar de pé, e todos o veem erguer-se.";
            t["Your culture begins"] = "A tua cultura começa";
            t["The Shelter becomes a Fortress, your people change with it, and every building gets its first level free."] = "O Abrigo torna-se uma Fortaleza, a tua gente muda com ele, e cada edifício recebe o primeiro nível grátis.";
            t["From then on your soldiers can take new ground."] = "A partir daí os teus soldados podem tomar terreno novo.";
            t["The three cultures"] = "As três culturas";
            t["One beginning, and three ways to go on."] = "Um só começo, e três maneiras de continuar.";
            t["Walls, towers and long bows. It holds what it has, trades, and grows stronger with time."] = "Muralhas, torres e arcos longos. Segura o que tem, negoceia e fica mais forte com o tempo.";
            t["Raiders with dark rites. Slaves do the work, and blood raises giants."] = "Saqueadores de ritos negros. Os escravos fazem o trabalho, e o sangue ergue gigantes.";
            t["Caravans on long roads. It lives from trade, moves fast, and can make peace with the curse."] = "Caravanas em longas estradas. Vive do comércio, move-se depressa e pode fazer as pazes com a maldição.";

            // ── Territory ─────────────────────────────────────────────────
            t["Ground belongs to whoever stands on it"] = "O terreno é de quem está nele";
            t["From Age 1 your soldiers take a territory by standing in it."] = "A partir da Era 1 os teus soldados tomam um território só por lá estarem.";
            t["Every territory has a meter"] = "Cada território tem um medidor";
            t["Empty: it changes hands"] = "Vazio: muda de mãos";
            t["Full: it is yours"] = "Cheio: é teu";
            t["Your soldiers alone: it rises, and faster with more of them."] = "Só os teus soldados: sobe, e mais depressa se forem mais.";
            t["Two armies: the stronger one pushes it its own way."] = "Dois exércitos: o mais forte empurra-o para o seu lado.";
            t["Nobody: it stays as it is, unless the curse holds two nodes there."] = "Ninguém: fica como está, a não ser que a maldição lá tenha dois nós.";
            t["Who counts"] = "Quem conta";
            t["Soldiers, riders, engines and heroes. Workers and Scouts do not."] = "Soldados, cavaleiros, engenhos e heróis. Trabalhadores e Batedores não.";
            t["Where"] = "Onde";
            t["Only next to territory that is linked to your Fortress."] = "Só ao lado de território ligado à tua Fortaleza.";
            t["Cursed ground"] = "Terreno amaldiçoado";
            t["Nobody can take a territory while any of it is cursed."] = "Ninguém pode tomar um território enquanto parte dele estiver amaldiçoada.";
            t["How much"] = "Quanto";
            t["As much as you can defend. There is no limit."] = "Tanto quanto consigas defender. Não há limite.";

            t["Hold it, lock it, lose it"] = "Segurar, trancar, perder";
            t["Ground is lost to an army, or to the curse."] = "O terreno perde-se para um exército ou para a maldição.";
            t["Held"] = "Seguro";
            t["Yours, also when your soldiers have left. An enemy army standing there takes it from you."] = "Teu, mesmo depois de os teus soldados saírem. Um exército inimigo que lá fique tira-to.";
            t["With a building on a node, or a Fortress, nobody can take the ground until that is razed."] = "Com um edifício sobre um nó, ou uma Fortaleza, ninguém toma o terreno enquanto não os arrasar.";
            t["Lost"] = "Perdido";
            t["Every building you have there collapses."] = "Todos os edifícios que lá tens desabam.";
            t["To take locked ground, raze what locks it. The game shows you those buildings through the fog."] = "Para tomares terreno trancado, arrasa o que o tranca. O jogo mostra-te esses edifícios através do nevoeiro.";

            t["No two territories are alike"] = "Não há dois territórios iguais";
            t["What kind it is decides which nodes it has."] = "O seu tipo decide que nós tem.";
            t["Home"] = "Casa";
            t["Supplies, iron and an outcrop of veilstone, all of them pure."] = "Mantimentos, ferro e um afloramento de Veilstone, todos puros.";
            t["Ordinary ground"] = "Terreno comum";
            t["Supplies, and often iron or veilstone."] = "Mantimentos, e muitas vezes ferro ou Veilstone.";
            t["Rich in iron"] = "Rico em ferro";
            t["Iron, and nothing else."] = "Ferro, e mais nada.";
            t["Rich in veilstone"] = "Rico em Veilstone";
            t["The most of it on the map, with the curse on it from the start."] = "A maior parte da que há no mapa, com a maldição em cima desde o início.";
            t["Sanctum"] = "Santuário";
            t["No nodes. It pays religion points and veilstone, and your sect powers recharge faster."] = "Sem nós. Paga pontos de religião e Veilstone, e os poderes das tuas seitas recarregam mais depressa.";
            t["Empty ground"] = "Terreno vazio";
            t["Room to build, and a way through."] = "Espaço para construir, e um caminho.";
            t["A Sanctum is taken by a large army that stands there a while with no enemy in it. It needs no link to your Fortress."] = "Um Santuário toma-se com um grande exército que lá fique algum tempo sem nenhum inimigo. Não precisa de ligação à tua Fortaleza.";

            t["Draw them, and only siege can break them."] = "Desenha-as, e só o cerco as parte.";
            t["Timber, for every culture, from the first minute."] = "De madeira, para todas as culturas, desde o primeiro minuto.";
            t["Alanthor's own. Research at any Wall Hub raises all of it at once."] = "Só de Alanthor. A investigação em qualquer Nó de Muralha sobe-a toda de uma vez.";
            t["Its highest level. Foot soldiers can go up and fight from the top."] = "O seu nível mais alto. Os soldados a pé podem subir e lutar lá de cima.";
            t["Drawing one"] = "Desenhar uma";
            t["Press, and drag along the line. Going back over it takes it away again."] = "Prime e arrasta ao longo da linha. Voltar por cima dela apaga-a.";
            t["Gates and towers"] = "Portões e torres";
            t["Turn a piece of the wall into one. Your own pass; an enemy has to break it."] = "Transforma um pedaço da muralha. Os teus passam; um inimigo tem de os partir.";
            t["Engines on the wall"] = "Engenhos na muralha";
            t["From its second level a stone wall carries engines, which shoot by themselves."] = "A partir do segundo nível uma muralha de pedra leva engenhos, que disparam sozinhos.";
            t["Where it breaks"] = "Onde se parte";
            t["It falls piece by piece, and anyone can climb over the rubble."] = "Cai pedaço a pedaço, e qualquer um pode subir pelos escombros.";

            // ── The curse ─────────────────────────────────────────────────
            t["What the curse does"] = "O que faz a maldição";
            t["Nobody plays it. It takes ground, and it wants the Shardroot."] = "Ninguém a joga. Toma terreno, e quer a Shardroot.";
            t["Its nodes"] = "Os seus nós";
            t["They rise on resource nodes, lock the territory, and keep a guard that grows."] = "Erguem-se sobre nós de recursos, trancam o território e têm uma guarda que cresce.";
            t["Its waves"] = "As suas vagas";
            t["It marches on the players, and hunts whoever carries the Shardroot."] = "Marcha contra os jogadores, e caça quem levar a Shardroot.";
            t["What you gain"] = "O que ganhas";
            t["Its dead pay religion points, a destroyed node a whole one, and the ground can be taken again."] = "Os seus mortos pagam pontos de religião, um nó destruído paga um inteiro, e o terreno pode voltar a ser tomado.";
            t["It is never gone for good. With no node left, it raises another."] = "Nunca desaparece de vez. Sem nenhum nó, ergue outro.";
            t["Where the crystal grows, nothing of yours is safe."] = "Onde o cristal cresce, nada do que é teu está seguro.";
            t["They are slowed and hurt for as long as they stand on it."] = "Ficam lentas e feridas enquanto lá estiverem.";
            t["They crumble, suffer more from every hit, and work slowly."] = "Desfazem-se, sofrem mais com cada golpe e trabalham devagar.";
            t["Cleansing Ward"] = "Guarda Purificadora";
            t["A Litharch plants it. It clears a circle that keeps growing, and the curse attacks it first: guard it."] = "É um Litharch que a planta. Limpa um círculo que vai crescendo, e a maldição ataca-a primeiro: defende-a.";
            t["One strong burst. It clears the ground at once, and leaves nothing standing."] = "Uma só rajada forte. Limpa o terreno de uma vez e não deixa nada de pé.";
            t["Ground you hold"] = "Terreno teu";
            t["In the territory of Alanthor and Feraldis the curse fades from its edge, except round a living node."] = "No território de Alanthor e de Feraldis a maldição recua a partir da borda, exceto à volta de um nó vivo.";
            t["It pays"] = "Compensa";
            t["Cleared ground earns religion points."] = "Terreno limpo dá pontos de religião.";

            // ── Religion ──────────────────────────────────────────────────
            t["Where religion points come from"] = "De onde vêm os pontos de religião";
            t["What you earn makes your sects grow. What you save pays for sect soldiers and heroes."] = "O que ganhas faz crescer as tuas seitas. O que guardas paga os soldados e os heróis das seitas.";
            t["The curse's dead"] = "Os mortos da maldição";
            t["Whoever strikes last is paid. The bigger the creature, the more."] = "Quem dá o último golpe recebe. Quanto maior a criatura, mais paga.";
            t["A whole point for each one you destroy."] = "Um ponto inteiro por cada um que destróis.";
            t["Cleansing"] = "Purificação";
            t["For every patch of cursed ground you clear."] = "Por cada pedaço de terreno amaldiçoado que limpas.";
            t["Enemy soldiers"] = "Soldados inimigos";
            t["Less than the curse pays, but it adds up."] = "Menos do que paga a maldição, mas vai somando.";
            t["The Temple"] = "O Templo";
            t["A little while it stands, and more for each curse kill."] = "Um pouco enquanto está de pé, e mais por cada morte da maldição.";
            t["Monuments"] = "Monumentos";
            t["A steady trickle while you hold them."] = "Um fio constante enquanto forem teus.";
            t["Sanctums"] = "Santuários";
            t["Each one pays for as long as it is yours."] = "Cada um paga enquanto for teu.";
            t["Sect soldiers"] = "Soldados das seitas";
            t["By the damage they do."] = "Pelo dano que fazem.";
            t["You can also buy a point in the religion menu ({0}). Each one costs more than the last."] = "Também podes comprar um ponto no menu da religião ({0}). Cada um custa mais do que o anterior.";

            t["Adopting a sect"] = "Adotar uma seita";
            t["Nothing to pay and nothing to research: adopt it, and earn points."] = "Nada a pagar e nada a investigar: adota-a e ganha pontos.";
            t["Without it you adopt nothing and cast nothing."] = "Sem ele não adotas nada nem lanças nada.";
            t["Free, at once, and for good. There is room for six."] = "Grátis, na hora e para sempre. Há lugar para seis.";
            t["It grows"] = "Ela cresce";
            t["First power, second power, level II and its hero, strongest power, level III."] = "Primeiro poder, segundo poder, nível II e o seu herói, poder mais forte, nível III.";
            t["One or many"] = "Uma ou várias";
            t["Every point is shared by the sects that still grow. One climbs at full speed, three at a third of it."] = "Cada ponto é repartido pelas seitas que ainda crescem. Uma sobe à velocidade toda, três a um terço dela.";
            t["Sets"] = "Conjuntos";
            t["All four sects of one culture, or two of each, bring a gift of their own."] = "As quatro seitas de uma cultura, ou duas de cada, trazem uma dádiva própria.";
            t["Casting"] = "Lançar poderes";
            t["From the column on the left edge, or with F1 to F6. Shift and Ctrl give the second and the third power."] = "Na coluna da borda esquerda, ou com F1 a F6. Shift e Ctrl dão o segundo e o terceiro poder.";
            t["The menu ({0})"] = "O menu ({0})";
            t["For every sect, what comes next and in how many points."] = "Para cada seita, o que vem a seguir e daqui a quantos pontos.";

            t["What a sect gives you"] = "O que uma seita te dá";
            t["Each is a small army, and a way to play."] = "Cada uma é um pequeno exército e uma maneira de jogar.";
            t["Powers"] = "Poderes";
            t["Up to three, each stronger with the level of the sect."] = "Até três, cada um mais forte com o nível da seita.";
            t["Its building"] = "O seu edifício";
            t["Workers raise it. It helps by standing there, trains the sect's people and sells its research."] = "Erguem-no os Trabalhadores. Ajuda só por estar de pé, treina a gente da seita e vende a sua investigação.";
            t["Its soldiers"] = "Os seus soldados";
            t["Far stronger than others. Each costs religion points besides its price."] = "Muito mais fortes do que os outros. Cada um custa pontos de religião além do preço.";
            t["Its hero"] = "O seu herói";
            t["One, once the sect has reached level II."] = "Um só, quando a seita chega ao nível II.";
            t["Its ward"] = "A sua guarda";
            t["A Litharch can serve one sect for life, and then plants the ward of that sect."] = "Um Litharch pode servir uma seita para toda a vida, e passa a plantar a guarda dessa seita.";
            t["The Petriarchy"] = "A Patriarquia";
            t["At the Temple a religion point also buys resources, and several buy an army of sect soldiers."] = "No Templo, um ponto de religião também compra recursos, e vários compram um exército de soldados das seitas.";
            t["The sects of {0}"] = "As seitas de {0}";
            t["The four sects of {0}, and who serves them."] = "As quatro seitas de {0}, e quem as serve.";
            t["Soldiers"] = "Soldados";

            // ── Heroes and victory ────────────────────────────────────────
            t["The strongest units there are. One of each, and they never lose a level."] = "As unidades mais fortes que há. Uma de cada, e nunca perdem um nível.";
            t["Every hero wears this bar, and everyone can read it"] = "Cada herói tem esta barra, e todos a podem ler";
            t["The coin: its level."] = "A moeda: o seu nível.";
            t["The thick bar: its health, in its owner's colour."] = "A barra grossa: a sua vida, na cor do dono.";
            t["The thin one: the way to its next level."] = "A fina: o caminho até ao nível seguinte.";
            t["Stronger"] = "Mais fortes";
            t["Any hero beats any other unit alone, and is a match for any other hero."] = "Um herói vence sozinho qualquer outra unidade, e está à altura de qualquer outro herói.";
            t["They grow"] = "Crescem";
            t["From kills, up to level 10: more health, more damage, new abilities."] = "Com abates, até ao nível 10: mais vida, mais dano, novas habilidades.";
            t["They come back"] = "Voltam";
            t["A fallen hero is trained again at the level it had. The higher that was, the more it costs."] = "Um herói caído volta a ser treinado no nível que tinha. Quanto mais alto era, mais custa.";
            t["They act by themselves"] = "Agem sozinhos";
            t["Abilities cast themselves within the hero's sight. Only the one of level 10 waits for you."] = "As habilidades lançam-se sozinhas dentro da visão do herói. Só a do nível 10 espera por ti.";

            t["The one ability of a hero that you cast yourself. It can end a match."] = "A única habilidade de um herói que és tu a lançar. Pode acabar uma partida.";
            t["A great army of veterans gathers round the king and fights for a time."] = "Um grande exército de veteranos junta-se à volta do rei e luta durante algum tempo.";
            t["A large share of every enemy's stores becomes yours."] = "Uma grande parte das reservas de cada inimigo passa a ser tua.";
            t["Every enemy on the map stands frozen, and enemy heroes lose their abilities for a while."] = "Todos os inimigos do mapa ficam imóveis, e os heróis inimigos perdem as habilidades por algum tempo.";
            t["Your whole army is healed, and those who have just fallen come back."] = "Todo o teu exército é curado, e os que acabaram de cair regressam.";
            t["Enemies on your ground lose most of their health, and nothing can hurt your buildings for a time."] = "Os inimigos no teu terreno perdem quase toda a vida, e nada pode danificar os teus edifícios durante algum tempo.";
            t["For a time every death near him pays you a part of its price, his own side's too."] = "Durante algum tempo, cada morte perto dele paga-te uma parte do seu preço, mesmo as do seu lado.";
            t["For a time your whole army fights in a frenzy and cannot die."] = "Durante algum tempo todo o teu exército luta em frenesim e não pode morrer.";
            t["Your whole army crosses the map to the place you choose."] = "Todo o teu exército atravessa o mapa até ao lugar que escolheres.";

            t["They pay from the first minute, and everyone wants them."] = "Pagam desde o primeiro minuto, e todos os querem.";
            t["Stand in the circle"] = "Entra no círculo";
            t["Any unit takes it, a Worker too. While enemies share the circle, nobody does."] = "Qualquer unidade o toma, até um Trabalhador. Enquanto houver inimigos no mesmo círculo, ninguém o toma.";
            t["Hold it"] = "Segura-o";
            t["It pays religion points, in Age 0 already."] = "Paga pontos de religião, já na Era 0.";
            t["Explore the ruins"] = "Explora as ruínas";
            t["You pay once, and get one of six blessings for good."] = "Pagas uma vez e recebes uma de seis bênçãos, para sempre.";
            t["One monument knows where the Shardroot lies. Whoever explores it is told, and nobody else."] = "Um dos monumentos sabe onde está a Shardroot. Quem o explorar fica a saber, e mais ninguém.";

            t["Hidden from the start. Only a hero can take it, and then everyone comes for it."] = "Escondida desde o início. Só um herói a pode levar, e depois vêm todos atrás dela.";
            t["Carry it"] = "Leva-a";
            t["The hero is Ascended: very hard to kill, and it throws crowds into the air. If it dies, everything near it dies too."] = "O herói fica Ascendido: muito difícil de matar, e atira multidões ao ar. Se morrer, morre tudo o que estiver perto.";
            t["Set it down"] = "Pousa-a";
            t["Nothing explodes. The power is gone, and any hero can pick it up."] = "Nada explode. O poder vai-se, e qualquer herói a pode apanhar.";
            t["Enshrine it"] = "Consagra-a";
            t["Very dear. Your army grows stronger, and a countdown to victory begins. If the Temple falls, it explodes."] = "Muito caro. O teu exército fica mais forte, e começa uma contagem para a vitória. Se o Templo cair, explode.";

            t["Ways to win"] = "Formas de vencer";
            t["A match ends in one of three ways."] = "Uma partida acaba de uma de três maneiras.";
            t["The last one standing"] = "O último de pé";
            t["A player is out when the last keystone falls: Fortress, Temple, landmark and sect buildings."] = "Um jogador sai quando cai a última pedra angular: Fortaleza, Templo, marco e edifícios das seitas.";
            t["Keep it in your Temple until the countdown ends."] = "Guarda-a no teu Templo até a contagem acabar.";
            t["The Sanctums"] = "Os Santuários";
            t["Hold them all until the countdown ends. Where there are three or more, all but one is enough."] = "Segura-os todos até a contagem acabar. Onde houver três ou mais, bastam todos menos um.";
            t["Nobody is taken by surprise"] = "Ninguém é apanhado de surpresa";
            t["Every countdown stands beside the clock, for everyone to see."] = "Cada contagem está ao lado do relógio, à vista de todos.";
            t["Rubble"] = "Escombros";
            t["While another keystone stands, a fallen one can be raised again on its rubble for part of its price."] = "Enquanto outra pedra angular estiver de pé, uma caída pode voltar a erguer-se sobre os seus escombros por parte do preço.";
            t["After the match"] = "Depois da partida";
            t["The Game Review shows who did what, and the whole match on the map."] = "A Análise da Partida mostra quem fez o quê, e a partida inteira no mapa.";

            // ── Tech tree ─────────────────────────────────────────────────
            t["Age 0"] = "Era 0";
            t["Everyone begins with these."] = "Todos começam com estes.";
            t["The way to Age 1"] = "O caminho para a Era 1";
            t["{0}: soldiers"] = "{0}: soldados";
            t["Who is trained where, and from which level of the building on."] = "Quem se treina onde, e a partir de que nível do edifício.";
            t["{0}: research for the army"] = "{0}: investigação do exército";
            t["What each building has to teach, level by level."] = "O que cada edifício ensina, nível a nível.";
            t["{0}: the other research"] = "{0}: a outra investigação";
            t["Economy, walls and faith."] = "Economia, muralhas e fé.";
            t["Sects at level {0}"] = "Seitas no nível {0}";
        }
    }
}
