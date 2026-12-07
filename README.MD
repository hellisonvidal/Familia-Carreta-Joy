# Carreta Joy 3D (Unity) 🚚🎶

Jogo 3D para Android feito em **Unity 6** (URP), com gráficos melhores. Package name unificado: `com.familia.carretajoy` (permite atualização in-place do app antigo).

## Versão atual: **v0.10.44**

### Principais recursos

- **Arthur e Afonso** com modelos em alta qualidade (103k/150k triângulos), esqueleto Humanoid — qualquer animação Mixamo serve sem deformar
- **Animações**: parado, andar, correr, dança Gangnam, pulo, mortal, flip, pirueta, parkour (rolar, deslizar, salto ninja, escalar mureta)
- **Ponta Grossa real**: ruas, relevo e bairros de verdade (OpenStreetMap + satélite), 231 mil construções, 86 mil árvores, Catedral, Estação Saudade, Vila Hilda, Estádio Germano Krüger
- **Turma completa** (9 personagens jogáveis): Arthur, Afonso, Chaves, Fofão, Chapolin, Máscara, Homem-Aranha, Capitão América, Hulk
- **Carreta** com neon, luzes coloridas no ritmo, faróis à noite, paradas de festa; 4 variações (Original, Neon, Tropical, Disco)
- **Mundo aberto**: escolha o personagem, explore a cidade, suba na carreta ou **dirija a carreta**
- **Câmera TPS** (sobre o ombro) padrão + minimapa com a carreta e a turma
- **Carreta segue o percurso sozinha** e a turma vai em cima dançando (ou: me seguem / parados)
- **Seletor de personagens com fotos**; botões ANDAR, CORRER e MANOBRAS
- **Controle de videogame** (Xbox, PlayStation e genéricos) no jogo e nos menus
- **Atualização por dentro do jogo** (menu inicial / Ajustes): baixa e instala sem navegador (compatível Android 8–16 e Windows)
- **5 danças** (Gangnam, Balanço, Charleston, Dança russa, Salsa): dançando, os botões de manobra trocam o estilo
- **Combos**: dois botões seguidos viram ESTRELA, REVERSÃO, GIRO NO AR, MORTAL LATERAL, CHUTE VOADOR, BREAK, MOONWALK
- **Gente na cidade**: pessoas passeando, conversando e dançando quando a carreta passa; gente sentada nos bancos da carreta
- **Trânsito**: 13 tipos de carro andando pelas ruas reais na mão certa
- **Pessoas com proporção humana** (Universal Base Characters CC0), com roupas, tons de pele e cabelos variados
- **Sons de torcida, palmas e gritos**; 10 músicas CC0 (funk, disco, house, dance, jazz)
- **Modo seguro** ao dirigir (~15 km/h)
- **Esqueletos simétricos, pernas retas e pés alinhados** em todos os 9 personagens e 35 animações (avatares Humanoid `CreateFromThisModel` nos personagens e avatares T-pose puros com `BindPose` dedicados para as animações, impedindo distorção na corrida)
- **Desvio de paredes** de prédios com SphereCast, destravamento automático da turma

### Histórico recente

| Versão | Mudanças principais |
|--------|---------------------|
| **0.10.44** | Corrigidas as **texturas e deformações dos ombros** nos 9 personagens (suavização espacial de pesos nas costuras UV sem perder as normais originais, centralização vertical do pivô do ombro na manga, relaxamento de UVs esticadas e filtragem de ruído nos normal maps); **carreta na mão direita da via** (`LANE = 1.5f`) com detecção lateral/ré para não colidir com carros que vêm no sentido contrário; responsividade aprimorada na tela de Combos do menu. |
| **0.10.43** | Carreta não bate mais nos carros do trânsito (freio por varredura do corpo todo e carros também cedem); **controles refeitos**: poucos botões na tela (correr/andar num só, dança dentro de MANOBRAS, câmera e noite na pausa), botões somem com teclado/controle e aparece uma faixa de dicas contextual, LB+A/B/X/Y como combinação no controle; **menu refeito** com texto que sempre cabe, ajustes em duas colunas, nova tela Controles e pausa com dia/noite e câmera. |
| **0.10.42** | Personagens não afundam mais no chão durante as **danças** (correção em tempo real da altura dos pés) e **controles de tela modernizados** (botões de vidro com anel colorido, joystick em anel translúcido). |
| **0.10.41** | Corrigidos pés virando e corpo distorcendo durante a **corrida**: criados Avatares T-pose puros com `BindPose` real em `Assets/AnimAvatars/` (fora de `Resources/`, 0 bytes no APK) aplicados via `CopyFromOther` em `Run`/`Walk`/`Flip`/`RunToFlip`/`Gangnam`/`Livres` (impedindo o Unity de gerar o Avatar da corrida a partir do Frame 0 com joelho esquerdo a `-132,8°` e tronco torcido), suavizada a torção exagerada de tronco/cabeça em `Run.fbx`, zeradas curvas residuais `Twist In-Out` / `Foot In-Out` em `ImportRules.cs` e adicionada trava de CI para ângulo dos pés durante a corrida |
| **0.10.40** | Revisão estrutural completa dos esqueletos de todos os 9 personagens: cabeças e colunas endireitadas (`Chapolin 26°→0°`, `Arthur 21°→0°`, `Afonso`, etc.), joelhos centralizados no eixo real das pernas (`Chaves`, `Fofão`, `Máscara`, `Aranha`, `Capitão`, `Hulk`), pés adiantados/flutuantes alinhados lado a lado em `Z=0` (`Aranha 10 cm→0`, `Capitão 8,7 cm→0` + tornozelo nivelado + `LeftToeBase` horizontal, `Hulk 5,5 cm→0`, `Chapolin` sem `hipYaw`, `Fofão`, `Máscara`), braços/ombros simetrizados (`Chapolin` cotovelo direito + pesos reajustados, `Afonso` ombros alinhados), `footPitch` padronizado em `34,7°`, pesos cruzados limpos e helper bones `headfront`/`Bone_045-046` removidos |
| **0.10.39** | Atualizador in-game corrigido no Android 8–16 (`CarretaInstallReceiver` explícito p/ `FLAG_MUTABLE`, keystore fixo restaurado, `User-Agent` + fallback `releases.atom`, barra de progresso nos Ajustes) e tênis/botas virados para dentro endireitados na malha 3D (Afonso `-24°→+2°`, Arthur, Chapolin, Aranha, Máscara, Chaves e Fofão) |
| **0.10.38** | Correção definitiva dos pés virados para trás e do build CI (`CreateFromThisModel` limpo, T-pose nas 28 animações Livres/CMU/Gangnam, limpeza de pesos cruzados entre joelhos, bota esquerda nivelada em Aranha/Capitão, cabeça do Hulk endireitada, diagnóstico real em world-space + `PlayableGraph` no CI, Android API 26+, e correções de controle/música/cidade/festa/atualizador) |
| **0.10.14** | Avatar de referência único (CopyFromOther) para 9 personagens; aliases Mixamo/Quaternius expandidos; match parcial |
| **0.10.13** | Skeleton hierarchy completa (Hips→Spine→Head, ombros→braços, pernas→dedos); proporções corporais corretas |
| **0.10.12** | SetupHumanDescription automático por bone name; keystore debug padrão no CI |
| **0.10.11** | Correção pernas tortas (Twist/In-Out zerados), package name unificado, limpeza tags antigas |
| **0.10.10** | Expansão correção pernas (todas curvas), versão sincronizada |
| **0.10.9**  | Package name fix para `com.familia.carretajoy` (atualização in-place) |

## Como o APK é gerado (GitHub Actions)

O workflow `.github/workflows/unity.yml` compila no Unity 6000.3.28f1 (imagem do GameCI) e publica um **pré-lançamento** `unity-vX.Y.Z` com:
- `CarretaJoy3D-vX.Y.Z.apk` (Android)
- `CarretaJoy3D-Setup-vX.Y.Z.exe` (Windows NSIS)

### Configure uma vez (obrigatório para o CI):

1. Crie conta grátis em <https://id.unity.com> (sem 2FA, senão a ativação automática falha)
2. No Unity Hub: *Preferências → Licenças → Adicionar → Obter uma licença Personal gratuita*
3. Ache o arquivo da licença:
   - Windows: `C:\ProgramData\Unity\Unity_lic.ulf`
   - Mac: `/Library/Application Support/Unity/Unity_lic.ulf`
   - Linux: `~/.local/share/unity3d/Unity/Unity_lic.ulf`
4. No GitHub: *Settings → Secrets and variables → Actions → New repository secret*:
   - `UNITY_LICENSE`: conteúdo inteiro do arquivo `.ulf`
   - `UNITY_EMAIL`: e-mail da conta Unity
   - `UNITY_PASSWORD`: senha da conta Unity
5. Vá em *Actions → APK Unity → Run workflow*

## Abrir no seu computador

Abra a pasta `unity` no Unity Hub com a versão **6000.3.28f1** e o módulo **Android Build Support**.

Depois use o menu **Carreta Joy → Preparar projeto** e aperte Play, ou **Carreta Joy → Gerar APK**.

### Validação de avatares Humanoid (editor)

```
Carreta Joy → Validar Avatares Humanoid
```
Gera `Assets/ValidateHumanoidReport.txt` com: bones faltando, roll de pernas, T-pose pés nivelados, escala, bones não mapeados.

### Controles (desktop)

| Tecla | Ação |
|-------|------|
| WASD / Setas | Andar |
| Espaço | Pular |
| Q | Mortal |
| E | Flip |
| R | Pirueta |
| Shift | Correr |
| F | Subir/Descer |
| G | Dançar |
| V | Dirigir/Sair |
| H | Buzina |
| C | Câmera |
| M | Minimapa |
| Tab | Trocar personagem |
| N | Dia/Noite |
| Esc | Pausa |
| Mouse | Girar câmera / Zoom |

## Próximas fases

1. Mundo aberto completo: 5 cidades com subidas/descidas, carros, pessoas, parkour e dirigir a carreta
2. Fantasias, Afonso começando agachado, combo e dança no ritmo
3. Menu inicial, tempo da volta (5/10/15/20 min), controle de videogame, atualizador e publicação no lugar da versão atual

---

**Créditos**: carros e casas Kenney (CC0), pessoas Quaternius (CC0), texturas ambientCG (CC0), sons OpenGameArt (CC0), capturas de movimento CMU (uso livre)