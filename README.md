# 🥬 Validade Certa

> Plataforma que conecta comércios locais a consumidores para vender, com desconto, produtos próximos da data de validade — e doar o que não for vendido.

![status](https://img.shields.io/badge/status-em%20desenvolvimento-yellow)
![.NET](https://img.shields.io/badge/.NET-11-512BD4)
![Blazor](https://img.shields.io/badge/Blazor-Web%20App-512BD4)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-PostGIS-336791)
![licença](https://img.shields.io/badge/licença-a%20definir-lightgrey)

Projeto nascido em **Parauapebas (PA)**, pensado para a realidade de cidades médias do interior: mercadinhos de bairro, padarias, hortifrútis e supermercados que perdem mercadoria todos os dias.

---

## 📌 Sumário

- [O problema](#-o-problema)
- [A solução](#-a-solução)
- [Princípio: custo zero](#-princípio-custo-zero)
- [Como funciona](#-como-funciona)
- [Reservas e controle de retirada](#-reservas-e-controle-de-retirada)
- [Páginas](#-páginas)
- [Funcionalidades](#-funcionalidades)
- [Regras de negócio](#-regras-de-negócio)
- [Design system](#-design-system)
- [Arquitetura e stack](#-arquitetura-e-stack)
- [Infraestrutura (gratuita)](#-infraestrutura-gratuita)
- [Modelo de dados (resumo)](#-modelo-de-dados-resumo)
- [Roadmap](#-roadmap)
- [Como rodar localmente](#-como-rodar-localmente)
- [Publicação (Render + Neon)](#-publicação-render--neon)
- [Base legal](#-base-legal)
- [Contribuindo](#-contribuindo)
- [Licença](#-licença)

---

## 🎯 O problema

- Comércios jogam fora produtos que ainda estão bons (tomate maduro demais, pão do dia anterior, iogurte a 2 dias da validade).
- O prejuízo é duplo: perde-se o produto e paga-se pelo descarte.
- O consumidor, do outro lado, procura economizar e não sabe onde há promoção.

## 💡 A solução

Uma vitrine local de **produtos específicos** (não "sacolas surpresa"), com foto, preço, desconto e data de validade, onde:

- o **comerciante** anuncia em poucos segundos;
- o **consumidor** encontra ofertas perto de casa, **reserva** e **retira na loja**, pagando no balcão;
- o que não vender pode ser **doado** a instituições parceiras, com registro e relatório.

---

## 💰 Princípio: custo zero

O projeto segue uma regra simples: **só gastar quando não houver alternativa gratuita viável.**

| Decisão | Alternativa paga evitada |
|---|---|
| Pagamento no balcão (Pix/dinheiro) na fase inicial | Taxas de gateway de pagamento |
| Login com e-mail/senha e Google (ASP.NET Core Identity) | SMS para código de verificação |
| Mapas com **Leaflet + OpenStreetMap**; lojista marca a loja no mapa | Google Maps API |
| Alertas por **Web Push** e e-mail | Mensagens de WhatsApp iniciadas pela plataforma |
| CSS próprio com tokens + ícones Lucide + fontes livres (Inter e Nunito) hospedadas no próprio site | Bibliotecas de UI/temas pagos |
| Bibliotecas open source (QRCoder, NetTopologySuite, SkiaSharp) | Componentes comerciais |
| Painel web para cadastro de produtos no MVP | Bot de WhatsApp (cobrado por mensagem desde out/2026) |

Custos que podem se tornar **necessários** mais adiante: domínio próprio (.com.br), hospedagem sem hibernação quando houver usuários reais e mensagens de WhatsApp acima da franquia gratuita.

---

## ⚙️ Como funciona

### Para o consumidor
1. Acessa o site (PWA — sem instalar nada) e vê ofertas próximas.
2. Filtra por categoria, bairro ou distância.
3. Reserva o produto (conta com e-mail confirmado) e acompanha em **Minhas reservas**.
4. Na loja, escaneia o **QR Code do balcão** e confirma a retirada; paga no balcão (Pix ou dinheiro).
5. Sem internet? Mostra o código de 6 dígitos no caixa.

### Para o estabelecimento
1. Cadastra a loja (nome, endereço, WhatsApp) e marca a localização no mapa.
2. Anuncia produtos pelo painel web (foto, preço, unidade, validade).
3. Imprime o cartaz com o QR Code do balcão; o cliente confirma a retirada sozinho (ou o lojista valida pelo código).
4. Acompanha relatório: itens vendidos, valor recuperado, clientes novos, kg salvos e doados.

### Cadastro via WhatsApp (fase futura)

```
Dono:  [foto] tomate 3,50 kg vence sexta
Bot:   Tomate — R$ 3,50/kg — validade 07/11.
       Publicar? 1-Sim  2-Corrigir
Dono:  1
Bot:   ✅ Publicado! Desconto progressivo está DESLIGADO.
```

> Desde 01/10/2026, a Meta cobra por mensagem de serviço após uma franquia mensal gratuita. O bot só entra quando o volume e a receita justificarem.

---

## 🧾 Reservas e controle de retirada

Sem pagamento no site, a venda é registrada quando o consumidor **confirma a retirada pelo QR Code fixo no balcão** da loja. O lojista não precisa dar baixa em cada venda.

### Fluxo

```
Consumidor reserva ──▶ ATIVA (quantidade separada, código de 6 dígitos, prazo de retirada)
        │
        ├── Consumidor escaneia o QR do balcão  ──▶ RETIRADA ✅ (data, hora, preço e método)
        ├── Lojista valida o código no painel  ──▶ RETIRADA ✅ (cliente sem internet)
        ├── Prazo acaba sem confirmação        ──▶ EXPIRADA (estoque volta à vitrine)
        └── Consumidor ou lojista cancela      ──▶ CANCELADA (lojista informa o motivo)
```

### Garantias
- **O mesmo QR tem duas funções:** quem escaneia sem reserva vê a página da loja; quem tem reserva ativa naquela loja confirma a retirada com um toque.
- **Sem baixa no GET:** a confirmação é um POST com antiforgery, então prévias de link e pré-carregamento não dão baixa.
- **Token secreto por loja:** o cartaz usa um token aleatório; "Gerar novo QR" invalida o cartaz anterior.
- **Concorrência:** produto e reserva usam controle otimista (`xmin`); dois clientes disputando o último item, só um consegue.
- **Exceções com o lojista:** validar pelo código e desfazer uma retirada confirmada por engano (até 12 h).
- **Anti-faltas:** até 3 reservas ativas por consumidor; 3 não comparecimentos em 30 dias bloqueiam novas reservas por 7 dias.
- **Lembrete por e-mail** 30 minutos antes do fim do prazo; reservas vencidas expiram sozinhas (serviço em segundo plano a cada minuto).

### Métricas por loja (base para negociação)
- Reservas criadas, retiradas e taxa de retirada
- Valor recuperado (preço reservado × quantidade)
- Clientes únicos e **clientes novos** trazidos pela plataforma
- Kg salvos e kg doados

> Como o pagamento acontece no balcão, o valor registrado é o preço anunciado no momento da reserva.

---

## 🗺️ Páginas

### Consumidor (público)
| # | Página | MVP |
|---|---|---|
| 1 | Início / vitrine (ofertas próximas + filtros) | ✅ |
| 2 | Detalhe do produto | ✅ |
| 3 | Página da loja | ✅ |
| 4 | Entrar / criar conta | ✅ |
| 5 | Minhas reservas (código e prazo) | ✅ |
| 6 | Como funciona | ✅ |
| 7 | Para comerciantes (captação de lojas) | ✅ |
| 8 | Termos de uso e privacidade (LGPD) | ✅ |
| 9 | Alertas e perfil | ⏳ |

### Estabelecimento (painel)
| # | Página | MVP |
|---|---|---|
| 10 | Cadastro da loja | ✅ |
| 11 | Painel — resumo do dia | ✅ |
| 12 | Produtos (lista) | ✅ |
| 13 | Novo / editar produto | ✅ |
| 14 | Reservas de hoje + validar código + cartaz do balcão (QR) | ✅ |
| 15 | Relatórios | ⏳ |
| 16 | Configurações (desconto progressivo, prazo de reserva) | ✅ |

### Administração
| # | Página | MVP |
|---|---|---|
| 17 | Aprovação de lojas | ✅ |
| 18 | Métricas por loja | ⏳ |

---

## ✨ Funcionalidades

### MVP
- [ ] Cadastro e login de estabelecimentos e consumidores
- [ ] Cadastro de produtos com foto, preço, unidade e validade
- [ ] Vitrine pública com busca por raio, categoria e bairro
- [ ] Reserva com prazo de retirada e confirmação pelo QR Code do balcão
- [ ] Validação pelo código e desfazer retirada pelo estabelecimento
- [ ] Remoção automática de produtos vencidos
- [ ] Desconto progressivo opcional (por produto)

### Próximas versões
- [ ] Relatórios e métricas por loja
- [ ] Alertas por interesse e localização (Web Push / e-mail)
- [ ] Fluxo de doação para instituições parceiras
- [ ] Bot de WhatsApp para cadastro de produtos
- [ ] Pagamento via Pix no site
- [ ] Controle de validade do estoque (alertas internos para o comerciante)

---

## 📏 Regras de negócio

### Validade
- Só é permitido anunciar produtos **dentro do prazo de validade**.
- Ao passar da validade, o produto é **despublicado automaticamente**.
- A responsabilidade sanitária pelo produto é do estabelecimento (declarada nos termos de uso).

### Desconto progressivo (adiado)
> Fora do MVP: o campo não aparece no cadastro de produtos. A ideia será validada com os lojistas do piloto antes de ser desenvolvida.
Cada produto tem a opção `DescontoProgressivoAtivo`:

| Situação | Comportamento |
|---|---|
| **Desligado** (padrão) | O preço informado fica fixo até o dono alterar. |
| **Ligado** | Um job diário recalcula o preço conforme a validade se aproxima. |

Faixas padrão (configuráveis por loja):

| Dias até a validade | Desconto sobre o preço original |
|---|---|
| 3 dias | 20% |
| 2 dias | 35% |
| Último dia | 50% |

- O preço **nunca** fica abaixo do `PrecoMinimo` definido pelo dono.
- O dono pode desligar o progressivo ou editar o preço a qualquer momento.

### Reservas
- A reserva expira se não for retirada no prazo (padrão: 2 horas, configurável pela loja, limitado ao dia da validade), com 15 minutos de tolerância.
- A quantidade reservada sai do estoque disponível até expirar, ser cancelada ou retirada.

### Doação
- Produto não vendido até o ponto de corte definido pela loja pode ser marcado como **"Doar"**.
- A instituição parceira é notificada para retirada.
- A doação é registrada para compor o relatório do estabelecimento.

---

## 🎨 Design system

### Conceito
**Fresco, acessível e confiável.** Verde comunica alimento fresco e sustentabilidade; laranja comunica apetite e oportunidade. O fundo creme remete a papel kraft e sacola de feira.

### Cores

| Token | Hex | Uso |
|---|---|---|
| `--color-primary` | `#15803D` | Marca, cabeçalho, links, confirmações |
| `--color-primary-light` | `#DCFCE7` | Fundos de destaque verde |
| `--color-action` | `#C2410C` | Botão "Reservar", badge de desconto |
| `--color-action-light` | `#FFEDD5` | Fundos de destaque laranja |
| `--color-background` | `#FAF7F2` | Fundo da página (creme) |
| `--color-surface` | `#FFFFFF` | Cards |
| `--color-text` | `#1C1917` | Texto principal |
| `--color-text-muted` | `#57534E` | Texto secundário |
| `--color-border` | `#E7E5E4` | Bordas e divisores |

### Semáforo de validade

| Estado | Fundo | Texto | Regra |
|---|---|---|---|
| Tranquilo | `#DCFCE7` | `#166534` | 4+ dias |
| Atenção | `#FEF3C7` | `#92400E` | 2–3 dias |
| Vence hoje | `#FEE2E2` | `#B91C1C` | último dia |

> Vermelho é usado **somente** para "vence hoje" e erros — em alimentos, vermelho em excesso sugere perigo.
> Todas as combinações de texto atendem ao contraste mínimo **WCAG AA (4,5:1)**.

### Tipografia (fontes livres, hospedadas no próprio site)
- **Nunito** — títulos (arredondada, amigável)
- **Inter** — textos e preços (use `font-variant-numeric: tabular-nums` nos valores)

### Fundamentos
- Mobile first; área mínima de toque de **44px**
- Espaçamento em múltiplos de **4px** (4, 8, 12, 16, 24, 32)
- Raio de borda: **12px** em cards, **999px** em chips e badges
- Ícones: **Lucide** (open source)
- Estilos em CSS próprio com variáveis (tokens), sem biblioteca de UI pesada na vitrine

### Responsividade

| Largura | Layout | Grade de ofertas |
|---|---|---|
| < 600px (base: 360px) | Navegação na barra inferior; chips com rolagem horizontal | 1 coluna |
| ≥ 600px | — | 2 colunas |
| ≥ 768px | Navegação sobe para o cabeçalho; chips quebram linha | 2 colunas |
| ≥ 1024px | — | 3 colunas |
| ≥ 1280px | Conteúdo até 1200px | 4 colunas |

Classes utilitárias: `.offer-grid` (grade de cards) e `.chip-row` (linha de filtros).

### Componentes principais
- **Card de oferta:** foto, badge de desconto, nome, preço original riscado, preço atual, badge de validade, loja e distância, botão "Reservar"
- Botões: primário (laranja), secundário (verde contorno), texto
- Chips de filtro (categoria, distância)
- Badges (desconto, validade, "Loja confiável")
- Código de reserva com QR Code
- Barra de navegação inferior (mobile): Ofertas · Reservas · Conta

---

## 🏗️ Arquitetura e stack

| Camada | Tecnologia |
|---|---|
| Plataforma | **.NET 11** / C# 15 |
| Web | **Blazor Web App** — SSR estático na vitrine pública; interatividade no painel do lojista |
| API | ASP.NET Core |
| Banco de dados | **PostgreSQL + PostGIS** (busca por raio e ordenação por distância) |
| ORM | Entity Framework Core + Npgsql + NetTopologySuite |
| Jobs agendados | `BackgroundService` (preço progressivo, expiração de reservas e produtos) |
| Autenticação | ASP.NET Core Identity + login com Google |
| Mapas | Leaflet + OpenStreetMap |
| QR Code | QRCoder |
| Imagens | Redimensionadas e convertidas para WebP no upload; armazenamento S3 compatível |
| Notificações | Web Push + e-mail |

### Por que SSR na vitrine?
- Abre rápido em 4G instável (HTML pronto, sem baixar runtime)
- Indexável pelo Google ("promoção mercado Parauapebas")
- Não mantém conexão aberta por visitante (menor custo de servidor)

```
[Consumidor - SSR/PWA] ──▶ [ASP.NET Core / Blazor Web App] ◀── [Painel do Lojista - interativo]
                                   │
                    ┌──────────────┼──────────────┐
                    ▼              ▼              ▼
          [PostgreSQL+PostGIS]  [Storage S3]  [Jobs em background]
```

---

## ☁️ Infraestrutura (gratuita)

| Necessidade | Opção gratuita | Observação |
|---|---|---|
| Código e CI/CD | GitHub + GitHub Actions | — |
| Banco de dados | Neon (Free) | Postgres serverless, sem cartão; hiberna sem uso |
| Imagens | Provedor S3 compatível (ex.: Cloudflare R2, Backblaze B2) | Bucket com leitura pública; ver [Publicação](#-publicação-render--neon) |
| Aplicação | Render (Free) ou similar | Hiberna após inatividade (primeiro acesso lento) |
| E-mail transacional | Plano gratuito de um provedor (ex.: Brevo, Resend) | Verificar franquia |
| Domínio | Subdomínio gratuito do provedor | Domínio .com.br só quando lançar |

> Os limites dos planos gratuitos mudam com frequência — confira no momento da criação.
> Quando houver usuários reais, a hibernação da aplicação passa a ser o primeiro custo que vale a pena pagar.

---

## 🗂️ Modelo de dados (resumo)

```
Estabelecimento
  Id, Nome, Tipo, Endereco, Localizacao (geography), TelefoneWhatsApp,
  PrazoReservaMinutos, Aprovado, Ativo

Produto
  Id, EstabelecimentoId, Nome, Categoria, Unidade, FotoUrl,
  PrecoOriginal, PrecoAtual, PrecoMinimo,
  DataValidade, Quantidade,
  DescontoProgressivoAtivo, Status (Ativo | Esgotado | Vencido | Doado)

Reserva
  Id, ProdutoId, ConsumidorId, Quantidade, PrecoUnitario, Codigo,
  CriadaEm, ExpiraEm, ValidadaEm,
  Status (Pendente | Retirada | Expirada | Cancelada | Divergente),
  ConfirmacaoConsumidor (bool?), Avaliacao (1–5)

Consumidor
  Id, Nome, Email, Faltas, SuspensoAte

InstituicaoParceira
  Id, Nome, Contato, Endereco

Doacao
  Id, ProdutoId, InstituicaoId, Quantidade, PesoKg, Data
```

---

## 🛣️ Roadmap

- **Fase 0 – Validação:** conversar com 10+ comerciantes locais; fechar 10–15 parceiros piloto.
- **Fase 1 – MVP:** vitrine, cadastro web, reservas com código/QR, expiração automática.
- **Fase 2 – Piloto (30 dias):** medir taxa de retirada, tempo médio até a venda e recompra.
- **Fase 3 – Relatórios e alertas:** métricas por loja, Web Push e e-mail; avaliar o desconto progressivo com os lojistas.
- **Fase 4 – Doação:** parcerias com instituições, relatório de impacto.
- **Fase 5 – Monetização:** assinatura para estabelecimentos → Pix integrado e comissão.
- **Fase 6 – WhatsApp:** bot de cadastro quando o volume justificar o custo.

---

## 🚀 Como rodar localmente

O ambiente roda inteiro em **Docker** — não é preciso instalar .NET SDK nem PostgreSQL na máquina.

### Pré-requisito
- Docker (com Docker Compose)

### Estrutura de arquivos Docker

```
.
├── docker-compose.yml          # banco (PostGIS) + app em modo watch + Adminer opcional
├── Dockerfile                  # imagem de produção (Render)
├── .dockerignore
├── .env.example                # copie para .env
├── docker/db/init/01-extensions.sql
└── src/ValidadeCerta.Web/      # projeto Blazor Web App
```

### Primeira vez

```bash
# 1. Variáveis de ambiente
cp .env.example .env

# 2. Criar a solução usando o SDK do container (sem instalar nada)
docker run --rm -v "${PWD}:/src" -w /src mcr.microsoft.com/dotnet/sdk:10.0 \
  bash scripts/criar-solucao.sh

# 3. Subir banco + aplicação
docker compose up -d
```

> **Linux:** adicione `--user "$(id -u):$(id -g)" -e HOME=/tmp` ao `docker run` para os arquivos não ficarem com dono root.
> **Windows (Git Bash):** rode pelo terminal do WSL ou prefixe o comando com `MSYS_NO_PATHCONV=1`.

### Estrutura da solução

```
src/
├── ValidadeCerta.Domain/          # Entidades, enums, value objects e regras puras
├── ValidadeCerta.Application/     # Casos de uso, DTOs e interfaces (repositórios, storage)
├── ValidadeCerta.Infrastructure/  # EF Core, PostgreSQL/PostGIS, storage, jobs
└── ValidadeCerta.Web/             # Blazor Web App + endpoints (host da aplicação)
tests/
├── ValidadeCerta.Domain.Tests/
└── ValidadeCerta.Application.Tests/
```

Dependências: `Web → Application + Infrastructure`, `Infrastructure → Application`, `Application → Domain`. O Domain não depende de ninguém.

Acesse: **http://localhost:8080**

### Comandos do dia a dia

| Ação | Comando |
|---|---|
| Subir tudo | `docker compose up -d` |
| Ver logs da aplicação | `docker compose logs -f app` |
| Parar tudo (libera memória) | `docker compose stop` |
| Só o banco | `docker compose up -d db` |
| Abrir o Adminer (admin do banco) | `docker compose --profile tools up -d adminer` → http://localhost:8081 |
| Rodar comando `dotnet` | `docker compose exec app dotnet <comando>` |
| Adicionar pacote NuGet | `docker compose exec app dotnet add src/ValidadeCerta.Web package <Pacote>` |
| Restaurar ferramentas (uma vez) | `docker compose exec app dotnet tool restore` |
| Criar migration | `docker compose exec app dotnet ef migrations add <Nome> --project src/ValidadeCerta.Infrastructure --startup-project src/ValidadeCerta.Web` |
| Aplicar migrations | `docker compose exec app dotnet ef database update --project src/ValidadeCerta.Infrastructure --startup-project src/ValidadeCerta.Web` |
| Rodar testes | `docker compose exec app dotnet test` |
| Apagar banco e começar do zero | `docker compose down -v` |

### Consumo de memória

| Container | Limite |
|---|---|
| `db` (PostGIS) | 512 MB |
| `app` (SDK + dotnet watch) | 1,5 GB |
| `adminer` (opcional) | 128 MB |

> O próprio Docker também reserva memória. No Windows (WSL2), defina um teto no arquivo `%UserProfile%\.wslconfig`.

---

## 🚀 Publicação (Render + Neon)

```
GitHub (merge na main) ──▶ Actions: testes + build da imagem ──▶ Deploy Hook ──▶ Render (Docker)
                                                                                    │
                                                    Neon (PostgreSQL + PostGIS) ◀───┤
                                                    Bucket S3 (fotos)          ◀────┘
```

Ao iniciar, a aplicação aplica as migrations (que também criam as extensões `postgis` e `unaccent`) e cria o Admin inicial. As chaves que protegem os cookies de login ficam no banco, então ninguém é deslogado quando o Render religa o serviço.

### 1. Banco no Neon

1. Crie um projeto em [neon.tech](https://neon.tech) na região **AWS US East (N. Virginia)** — a mesma do Render, para reduzir a latência.
2. Em **Connect**, copie os dados da conexão **direta** (desmarque *Connection pooling*; o pooler não combina com as migrations).
3. Monte a connection string no formato do .NET:

```
Host=ep-xxxx.us-east-1.aws.neon.tech;Database=neondb;Username=neondb_owner;Password=SENHA;SSL Mode=Require
```

As extensões `postgis` e `unaccent` são criadas pela primeira migration; não é preciso habilitá-las à mão.

### 2. Bucket de imagens (S3 compatível)

Qualquer provedor S3 compatível serve. Crie um bucket com **leitura pública** e uma chave de acesso com permissão de escrita nele. Exemplos de configuração:

| Variável | Cloudflare R2 | Backblaze B2 |
|---|---|---|
| `Storage__S3__ServiceUrl` | `https://<account-id>.r2.cloudflarestorage.com` | `https://s3.<região>.backblazeb2.com` |
| `Storage__S3__Region` | `auto` | a região do bucket (ex.: `us-east-005`) |
| `Storage__S3__PublicBaseUrl` | a URL pública do bucket (`https://pub-xxxx.r2.dev`) | `https://f005.backblazeb2.com/file/<bucket>` |

> Confira as condições do plano gratuito de cada provedor antes de criar a conta.

### 3. Serviço no Render

1. Em [render.com](https://render.com): **New → Blueprint**, escolha este repositório. O arquivo [`render.yaml`](render.yaml) cria o Web Service (Docker, plano Free, região Virginia, health check em `/health`).
2. Preencha as variáveis marcadas como secretas:

| Variável | Valor |
|---|---|
| `ConnectionStrings__Default` | connection string do Neon (passo 1) |
| `Admin__Email` / `Admin__Password` | Admin inicial (mín. 8 caracteres, com letras e números) |
| `Authentication__Google__ClientId` / `ClientSecret` | credenciais OAuth do Google (opcional) |
| `Storage__S3__ServiceUrl`, `Bucket`, `AccessKeyId`, `SecretAccessKey`, `PublicBaseUrl` | dados do bucket (passo 2) |
| `Legal__ControllerName` / `Legal__ControllerDocument` / `Legal__ContactEmail` / `Legal__ContactPhone` | razão social, CNPJ, e-mail e celular de contato exibidos em Sobre, nos Termos e na Política de privacidade |
| `Email__FromAddress` / `Email__Smtp__Username` / `Email__Smtp__Password` | remetente e credenciais SMTP dos e-mails de confirmação e de nova senha. No Gmail: o próprio endereço e uma senha de app (Conta Google → Segurança → Senhas de app). `Email__Smtp__Host` e `Email__Smtp__Port` já vêm com `smtp.gmail.com` e `587`; para trocar de provedor (ex.: Brevo), basta mudar essas variáveis |
| `Site__BaseUrl` (opcional) | endereço público usado nos links dos e-mails de lembrete de reserva. Se não for definido, usa a `RENDER_EXTERNAL_URL` que o Render preenche sozinho; defina só ao usar domínio próprio |
| `Seo__GoogleSiteVerification` (opcional) | código da meta tag de verificação do Google Search Console (só o valor de `content`). O site também publica `/robots.txt` e `/sitemap.xml` com as páginas públicas, lojas aprovadas e produtos visíveis |

3. Depois do primeiro deploy, confira `https://<serviço>.onrender.com/health` (deve responder `Healthy`) e `/health/db` (testa a conexão com o banco).

### 4. Deploy automático pela `main`

O `render.yaml` desliga o auto-deploy do Render: quem publica é o workflow [`deploy.yml`](.github/workflows/deploy.yml), que só dispara depois de os testes e o build da imagem passarem.

1. No Render: **Settings → Deploy Hook** → copie a URL.
2. No GitHub: **Settings → Secrets and variables → Actions → New repository secret** → `RENDER_DEPLOY_HOOK_URL` com a URL copiada.

A partir daí, todo merge na `main` publica sozinho. Também é possível disparar pela aba **Actions → Deploy → Run workflow**.

### 5. Login com Google em produção

No Google Cloud Console, adicione o redirecionamento `https://<serviço>.onrender.com/conta/google-retorno` ao cliente OAuth e mude o app de **Teste** para **Em produção** (os escopos básicos não exigem revisão).

### Endpoints de saúde

| Endpoint | Uso |
|---|---|
| `/health` | Health check do Render. Não consulta o banco, para o Neon poder hibernar sem gastar as horas grátis. |
| `/health/db` | Teste manual da conexão com o banco. |

### Limitações do plano gratuito

- O Render hiberna o serviço após ~15 min sem acesso; o primeiro acesso depois disso demora para responder.
- O Neon suspende o banco sem uso; a primeira consulta depois disso é um pouco mais lenta (a aplicação tenta de novo automaticamente).
- O disco do Render é apagado a cada deploy — por isso as fotos vão para o bucket S3.

---

## ⚖️ Base legal

- **Lei nº 15.224/2025** — Política Nacional de Combate à Perda e ao Desperdício de Alimentos. Protege doadores e intermediários (responsabilidade civil apenas em caso de dolo), cria o **Selo Doador de Alimentos** e prevê o uso de aplicativos e sites para aproximar quem doa de quem recebe.
- **Código de Defesa do Consumidor** — é proibido comercializar produtos com validade vencida; a plataforma impede esse cenário por regra de sistema.
- **LGPD** — dados pessoais de consumidores e lojistas tratados conforme a Lei nº 13.709/2018.

> Este projeto não presta assessoria jurídica. Estabelecimentos devem seguir as normas sanitárias vigentes.

---

## 🤝 Contribuindo

Sugestões e contribuições são bem-vindas! Abra uma *issue* para discutir a ideia antes de enviar um *pull request*.

---

## 📄 Licença

A definir.

---

Feito com 💚 em Parauapebas – PA.
