# 📏 Regras de negócio — Validade Certa

> Documento de referência das regras do sistema. Cada regra tem um código (ex.: `RN-RES-03`) para ser citado em issues, pull requests e testes.
> Valores marcados com ⚙️ são **parâmetros** — estão reunidos na [seção 15](#15-parâmetros-configuráveis) com seus valores padrão.

## Sumário

1. [Atores e conceitos](#1-atores-e-conceitos)
2. [Contas e acesso](#2-contas-e-acesso--rn-con)
3. [Estabelecimentos](#3-estabelecimentos--rn-est)
4. [Produtos](#4-produtos--rn-pro)
5. [Preço e desconto progressivo](#5-preço-e-desconto-progressivo--rn-pre)
6. [Vitrine e busca](#6-vitrine-e-busca--rn-vit)
7. [Reservas](#7-reservas--rn-res)
8. [Faltas e suspensão do consumidor](#8-faltas-e-suspensão-do-consumidor--rn-fal)
9. [Confiabilidade da loja](#9-confiabilidade-da-loja--rn-cnf)
10. [Validade e conformidade](#10-validade-e-conformidade--rn-san)
11. [Doação](#11-doação--rn-doa)
12. [Notificações](#12-notificações--rn-not)
13. [Métricas e relatórios](#13-métricas-e-relatórios--rn-met)
14. [Administração e privacidade](#14-administração-e-privacidade--rn-adm--rn-lgp)
15. [Parâmetros configuráveis](#15-parâmetros-configuráveis)
16. [Pontos em aberto](#16-pontos-em-aberto)

---

## 1. Atores e conceitos

| Termo | Definição |
|---|---|
| **Visitante** | Pessoa navegando sem login. |
| **Consumidor** | Usuário logado que reserva produtos. |
| **Lojista** | Usuário responsável por um estabelecimento. |
| **Admin** | Equipe da plataforma; aprova lojas e modera conteúdo. |
| **Estabelecimento (loja)** | Comércio que anuncia produtos: mercadinho, supermercado, padaria, hortifrúti, açougue etc. |
| **Instituição parceira** | Entidade que recebe doações (fase futura). |
| **Anúncio / produto** | Item específico à venda com desconto, com foto, preço e validade. |
| **Reserva** | Compromisso do consumidor de retirar e pagar o produto na loja dentro de um prazo. |
| **Dias restantes** | `DataValidade − data de hoje`, em dias inteiros. No dia da validade, vale **0**. |

**Fuso horário:** todas as datas são salvas em UTC e todos os cálculos de dia, prazo e validade usam o fuso `America/Belem`.

---

## 2. Contas e acesso — `RN-CON`

| Código | Regra |
|---|---|
| RN-CON-01 | Visitantes podem navegar pela vitrine, ver produtos e lojas sem login. |
| RN-CON-02 | Reservar exige conta de consumidor com **e-mail confirmado**. |
| RN-CON-03 | O cadastro é feito com e-mail e senha ou com conta Google. O e-mail é único na plataforma. |
| RN-CON-04 | O aceite dos Termos de Uso e da Política de Privacidade é obrigatório no cadastro; a versão aceita e a data ficam registradas. |
| RN-CON-05 | Um mesmo usuário pode ter os perfis Consumidor e Lojista. |
| RN-CON-06 | O lojista **não pode reservar** produtos da própria loja. |
| RN-CON-07 | Não existe cadastro público de Admin; o primeiro Admin é criado por variáveis de ambiente. |
| RN-CON-08 | Usuário suspenso consegue entrar e ver suas reservas, mas não consegue criar novas. |

---

## 3. Estabelecimentos — `RN-EST`

| Código | Regra |
|---|---|
| RN-EST-01 | No MVP, cada conta de lojista gerencia **um** estabelecimento. |
| RN-EST-02 | Campos obrigatórios: nome, tipo, endereço, **ponto no mapa**, WhatsApp, horário de funcionamento e documento (CNPJ ou CPF do responsável). |
| RN-EST-03 | Status possíveis: `AguardandoAprovacao`, `Aprovada`, `Recusada`, `Suspensa`, `Inativa`. |
| RN-EST-04 | Toda loja nova começa em `AguardandoAprovacao`. A recusa exige motivo, que é mostrado ao lojista. |
| RN-EST-05 | Somente lojas `Aprovada` aparecem na vitrine e recebem reservas. Antes da aprovação, o lojista pode cadastrar produtos, mas eles não ficam visíveis. |
| RN-EST-06 | Alterar endereço ou localização envia a loja de volta para `AguardandoAprovacao`. |
| RN-EST-07 | O lojista pode inativar a própria loja: os produtos saem da vitrine e as reservas pendentes continuam valendo até expirarem ou serem validadas. |
| RN-EST-08 | O lojista configura: prazo de reserva ⚙️, faixas do desconto progressivo ⚙️ e ponto de corte para doação ⚙️. |

---

## 4. Produtos — `RN-PRO`

### Cadastro

| Código | Regra |
|---|---|
| RN-PRO-01 | Campos obrigatórios: nome, categoria, unidade, preço original, preço de oferta, data de validade, quantidade, conservação (ambiente, refrigerado ou congelado) e **foto**. |
| RN-PRO-02 | A foto deve ser do produto real que será entregue, não uma imagem ilustrativa. |
| RN-PRO-03 | O preço de oferta deve ser **menor** que o preço original, com desconto mínimo de ⚙️ 10%. |
| RN-PRO-04 | A data de validade não pode estar no passado. |
| RN-PRO-05 | Para itens sem validade impressa (hortifrúti, pães, frios fatiados), o lojista informa a **data limite de venda**, que funciona como validade para todas as regras. |
| RN-PRO-06 | A quantidade é sempre um número **inteiro**. Produtos vendidos por peso são anunciados em porções (ex.: "bandeja de ~1 kg"). |
| RN-PRO-07 | O peso estimado por unidade é opcional; quando informado, alimenta a métrica de kg salvos. |
| RN-PRO-08 | Não é permitido anunciar: medicamentos, bebidas alcoólicas (fora do MVP), produtos com embalagem violada, itens em recall ou impróprios para consumo. |

### Estoque e status

| Código | Regra |
|---|---|
| RN-PRO-09 | **Disponível** = quantidade total − reservas pendentes − reservas retiradas. |
| RN-PRO-10 | Status possíveis: `Ativo`, `Pausado`, `Esgotado`, `Vencido`, `Doado`. |
| RN-PRO-11 | Quando o disponível chega a zero, o produto passa a `Esgotado`. Se uma reserva expirar ou for cancelada, ele volta a `Ativo`. |
| RN-PRO-12 | O lojista pode pausar e reativar um produto a qualquer momento. Pausar não cancela reservas pendentes. |

### Edição e exclusão

| Código | Regra |
|---|---|
| RN-PRO-13 | O lojista pode editar o produto a qualquer momento. |
| RN-PRO-14 | Mudanças de preço **não afetam** reservas já feitas (o preço fica congelado na reserva — RN-RES-06). |
| RN-PRO-15 | A quantidade total não pode ser reduzida abaixo do que já está reservado ou retirado. |
| RN-PRO-16 | Produto com reserva pendente não pode ser excluído. A exclusão é lógica: o histórico permanece para os relatórios. |

---

## 5. Preço e desconto progressivo — `RN-PRE`

| Código | Regra |
|---|---|
| RN-PRE-01 | O desconto progressivo é **desligado por padrão**. Desligado, o preço de oferta fica fixo até o lojista alterar. |
| RN-PRE-02 | Para ligar o desconto progressivo, o **preço mínimo** é obrigatório e deve ser menor ou igual ao preço de oferta. |
| RN-PRE-03 | Faixas padrão ⚙️, aplicadas sobre o **preço original**: |

| Dias restantes | Desconto |
|---|---|
| 3 | 20% |
| 2 | 35% |
| 1 ou 0 (véspera e dia da validade) | 50% |

| Código | Regra |
|---|---|
| RN-PRE-04 | Preço calculado = `máx(preço original × (1 − desconto da faixa), preço mínimo)`. |
| RN-PRE-05 | O recálculo **nunca aumenta** o preço: o novo preço é o menor entre o preço atual e o calculado. Um preço mais baixo definido manualmente pelo lojista é mantido. |
| RN-PRE-06 | O recálculo acontece uma vez por dia, logo após a meia-noite (`America/Belem`), e também ao iniciar a aplicação. |
| RN-PRE-07 | Valores são arredondados **para baixo** no centavo. |
| RN-PRE-08 | O percentual exibido é `1 − preço atual ÷ preço original`, arredondado para inteiro. |

---

## 6. Vitrine e busca — `RN-VIT`

| Código | Regra |
|---|---|
| RN-VIT-01 | A vitrine mostra apenas produtos que atendem **todas** as condições: status `Ativo`, disponível > 0, dentro da validade e de loja `Aprovada`. |
| RN-VIT-02 | O filtro de validade é aplicado **na consulta**, sem depender do job (a hospedagem gratuita pode hibernar e atrasar os jobs). |
| RN-VIT-03 | Localização do consumidor: pela permissão do navegador; sem permissão, por bairro escolhido ou pelo centro de Parauapebas. |
| RN-VIT-04 | A localização do consumidor é usada só para a busca e **não é armazenada**. |
| RN-VIT-05 | Raio padrão ⚙️ 5 km, com opções de 1, 3, 5, 10 e 20 km. A distância exibida é em linha reta. |
| RN-VIT-06 | Ordenação padrão por distância. Alternativas: maior desconto, vence antes e menor preço. |
| RN-VIT-07 | Lojas fechadas no momento aparecem com o aviso "Abre às HH:MM", e seus produtos não podem ser reservados. |
| RN-VIT-08 | Cada produto exibe o selo de validade: verde (4 dias ou mais), amarelo (2 a 3 dias), vermelho (vence hoje ou amanhã). |

---

## 7. Reservas — `RN-RES`

### Criação

| Código | Regra |
|---|---|
| RN-RES-01 | Só pode reservar quem atende RN-CON-02, não está suspenso e não é o lojista da loja (RN-CON-06). |
| RN-RES-02 | Cada reserva contém **um produto**. Vários produtos, mesmo da mesma loja, geram reservas separadas. |
| RN-RES-03 | Quantidade: no mínimo 1, no máximo o menor entre o disponível e o limite por reserva ⚙️ 5. |
| RN-RES-04 | Limite de reservas pendentes simultâneas por consumidor ⚙️ 3. |
| RN-RES-05 | Só é possível reservar com a loja **aberta** e se faltarem pelo menos ⚙️ 30 minutos para o fechamento. |
| RN-RES-06 | O preço unitário é **congelado** no momento da reserva. |
| RN-RES-07 | A quantidade reservada sai do disponível imediatamente. Se dois consumidores disputarem o último item, vale a primeira reserva confirmada pelo banco; o outro recebe "Produto esgotado". |
| RN-RES-08 | Código de reserva: 6 dígitos numéricos, único entre as reservas pendentes da loja, acompanhado de QR Code. O QR não contém dados pessoais. |

### Prazo

| Código | Regra |
|---|---|
| RN-RES-09 | O prazo (`ExpiraEm`) é o **menor** entre: agora + prazo da loja ⚙️ 2 h, o horário de fechamento da loja e o fim do dia da validade. |
| RN-RES-10 | Após `ExpiraEm` há uma tolerância ⚙️ de 15 minutos em que o lojista ainda pode validar. Passada a tolerância, a reserva expira. |

### Ciclo de vida

```
            ┌─────────────── lojista valida o código ──────────────▶ RETIRADA
            │
PENDENTE ───┼─── consumidor ou lojista cancela ────────────────────▶ CANCELADA
            │
            └─── prazo + tolerância sem validação ─────────────────▶ EXPIRADA

RETIRADA ou EXPIRADA ── resposta do consumidor em conflito ───────▶ DIVERGENTE
```

| Código | Regra |
|---|---|
| RN-RES-11 | Só reservas `Pendente` podem ser validadas ou canceladas. |
| RN-RES-12 | O lojista só valida reservas da própria loja. A validação registra data, hora e o usuário que validou. |
| RN-RES-13 | Após ⚙️ 5 códigos errados em 10 minutos, a validação da loja fica bloqueada por 10 minutos. |
| RN-RES-14 | O consumidor pode cancelar sem penalidade até `ExpiraEm`. |
| RN-RES-15 | O lojista pode cancelar informando o motivo (produto avariado, erro de estoque etc.). Isso não gera falta para o consumidor e entra na métrica de cancelamentos da loja. |
| RN-RES-16 | Reserva cancelada ou expirada devolve a quantidade ao disponível. |

### Pagamento e retirada

| Código | Regra |
|---|---|
| RN-RES-17 | O pagamento é feito **na loja** (Pix, dinheiro ou cartão, conforme a loja). A plataforma não intermedeia pagamentos no MVP. |
| RN-RES-18 | A loja deve honrar o preço congelado na reserva: a oferta anunciada vincula o fornecedor (CDC, art. 30). |
| RN-RES-19 | A loja não pode condicionar a retirada à compra de outros produtos (venda casada — CDC, art. 39, I). |
| RN-RES-20 | O valor registrado da venda é preço congelado × quantidade, mesmo que a pesagem no balcão dê diferença. |

### Dupla confirmação e avaliação

| Código | Regra |
|---|---|
| RN-RES-21 | Depois que a reserva fica `Retirada` ou `Expirada`, o consumidor recebe a pergunta "Você retirou o produto?". |

| Status da reserva | Resposta | Resultado |
|---|---|---|
| Retirada | Sim | Mantém `Retirada` |
| Retirada | Não | `Divergente` |
| Expirada | Sim | `Divergente` (falta não é contabilizada até análise) |
| Expirada | Não | Mantém `Expirada` e confirma a falta |
| Qualquer | Sem resposta em 48 h | Mantém o status |

| Código | Regra |
|---|---|
| RN-RES-22 | Reservas `Divergente` são analisadas pelo Admin, que decide o status final. |
| RN-RES-23 | Só reservas `Retirada` podem ser avaliadas: nota de 1 a 5 e comentário opcional, até 7 dias após a retirada. Comentários passam por moderação. |

---

## 8. Faltas e suspensão do consumidor — `RN-FAL`

| Código | Regra |
|---|---|
| RN-FAL-01 | Reserva `Expirada` gera **1 falta** para o consumidor. Não gera falta se foi cancelada pelo lojista ou se uma divergência for resolvida a favor do consumidor. |
| RN-FAL-02 | Faltas contam por ⚙️ 30 dias. |
| RN-FAL-03 | Na 2ª falta dentro do período, o consumidor recebe um aviso. |
| RN-FAL-04 | Com ⚙️ 3 faltas em 30 dias, o consumidor fica suspenso de reservar por ⚙️ 7 dias. |
| RN-FAL-05 | Nova suspensão dentro de 90 dias aumenta o período para ⚙️ 30 dias. |

---

## 9. Confiabilidade da loja — `RN-CNF`

| Código | Regra |
|---|---|
| RN-CNF-01 | O selo **"Loja confiável"** é concedido quando, nos últimos 60 dias: ≥ 20 reservas concluídas, divergências < 5%, cancelamentos pelo lojista < 10% e nota média ≥ 4. |
| RN-CNF-02 | O selo é recalculado diariamente e removido automaticamente se a loja deixar de cumprir os critérios. |
| RN-CNF-03 | ⚙️ 3 divergências confirmadas contra a loja em 30 dias geram análise do Admin, que pode suspender a loja. |
| RN-CNF-04 | Consumidores podem **denunciar** um anúncio (vencido, impróprio, preço não honrado). Denúncias vão para a fila do Admin, que pode pausar o anúncio. |

---

## 10. Validade e conformidade — `RN-SAN`

| Código | Regra |
|---|---|
| RN-SAN-01 | É proibido anunciar ou reservar produto vencido (CDC, art. 18, § 6º, I). |
| RN-SAN-02 | O produto é considerado vencido a partir de 00:00 do dia seguinte à validade. O job muda o status para `Vencido`; a vitrine já o esconde pela consulta (RN-VIT-02). |
| RN-SAN-03 | Reservas pendentes de um produto que venceu expiram junto, sem gerar falta para o consumidor. |
| RN-SAN-04 | Ao anunciar, o lojista declara que o produto está próprio para consumo e armazenado corretamente. A responsabilidade sanitária é do estabelecimento (Termos de Uso). |
| RN-SAN-05 | A condição de conservação (refrigerado/congelado) é exibida no anúncio. |

---

## 11. Doação — `RN-DOA`

> Fase futura (fora do MVP).

| Código | Regra |
|---|---|
| RN-DOA-01 | Só instituições parceiras **aprovadas pelo Admin** recebem doações pela plataforma. |
| RN-DOA-02 | A doação é feita para a instituição, nunca diretamente a pessoas físicas. |
| RN-DOA-03 | Quando o produto atinge o ponto de corte ⚙️ (padrão: 2 horas antes do fechamento no último dia de validade), o lojista recebe a opção "Doar". |
| RN-DOA-04 | Só pode ser doada a quantidade disponível; reservas pendentes continuam valendo. |
| RN-DOA-05 | Ao marcar "Doar", o produto sai da vitrine com status `Doado` e as instituições próximas são notificadas. |
| RN-DOA-06 | A instituição tem até o fim do dia da validade para aceitar e retirar. Sem aceite, a doação é cancelada. |
| RN-DOA-07 | Cada doação registra produto, quantidade, peso estimado, instituição e data, para o relatório da loja. |

---

## 12. Notificações — `RN-NOT`

| Código | Evento | Para | Canal (MVP) |
|---|---|---|---|
| RN-NOT-01 | Reserva criada (código + prazo) | Consumidor | Tela + e-mail |
| RN-NOT-02 | Nova reserva | Lojista | Painel + e-mail |
| RN-NOT-03 | Faltam ⚙️ 30 min para expirar | Consumidor | Web Push |
| RN-NOT-04 | Reserva cancelada pelo lojista | Consumidor | E-mail + Web Push |
| RN-NOT-05 | Pergunta "Você retirou?" | Consumidor | E-mail |
| RN-NOT-06 | Loja aprovada ou recusada | Lojista | E-mail |
| RN-NOT-07 | Aviso de faltas e suspensão | Consumidor | E-mail |
| RN-NOT-08 | Alertas por interesse (fase futura), no máximo ⚙️ 3 por dia | Consumidor | Web Push |

---

## 13. Métricas e relatórios — `RN-MET`

| Código | Métrica | Definição |
|---|---|---|
| RN-MET-01 | Reservas | Total criadas no período. |
| RN-MET-02 | Taxa de retirada | `Retiradas ÷ (Retiradas + Expiradas)`. |
| RN-MET-03 | Valor recuperado | Soma de preço congelado × quantidade das reservas `Retirada`. |
| RN-MET-04 | Clientes únicos | Consumidores distintos com ao menos uma retirada. |
| RN-MET-05 | Clientes recorrentes | Consumidores com 2 ou mais retiradas na mesma loja. |
| RN-MET-06 | Kg salvos | Soma do peso estimado das unidades retiradas (quando informado). |
| RN-MET-07 | Kg doados | Soma do peso estimado das doações concluídas. |
| RN-MET-08 | Taxa de cancelamento da loja | Cancelamentos pelo lojista ÷ reservas criadas. |

| Código | Regra |
|---|---|
| RN-MET-09 | O lojista vê apenas as métricas da própria loja; o Admin vê todas. |

---

## 14. Administração e privacidade — `RN-ADM` / `RN-LGP`

### Administração

| Código | Regra |
|---|---|
| RN-ADM-01 | O Admin aprova, recusa e suspende lojas; suspende consumidores; analisa divergências e denúncias; pausa ou remove anúncios. |
| RN-ADM-02 | Toda ação do Admin exige motivo e é registrada em log de auditoria (quem, quando, o quê, motivo). |
| RN-ADM-03 | A loja ou o consumidor afetado é notificado da ação e do motivo. |

### Privacidade (LGPD)

| Código | Regra |
|---|---|
| RN-LGP-01 | Na reserva, o lojista vê apenas o **primeiro nome** do consumidor e o código — nunca e-mail ou telefone. |
| RN-LGP-02 | A localização do consumidor não é armazenada (RN-VIT-04). |
| RN-LGP-03 | O usuário pode excluir a conta. Antes disso, precisa cancelar as reservas pendentes. |
| RN-LGP-04 | Na exclusão, os dados pessoais são apagados; o histórico de reservas é mantido **anonimizado** para as métricas. |
| RN-LGP-05 | O documento (CNPJ/CPF) da loja é visível só para o Admin. |

---

## 15. Parâmetros configuráveis

| Parâmetro | Padrão | Quem configura |
|---|---|---|
| Faixas do desconto progressivo | 3 d → 20% · 2 d → 35% · 1–0 d → 50% | Loja |
| Desconto mínimo do anúncio | 10% | Sistema |
| Prazo de reserva | 2 h (de 30 min a 24 h) | Loja |
| Tolerância de validação após o prazo | 15 min | Sistema |
| Antecedência mínima do fechamento para reservar | 30 min | Sistema |
| Quantidade máxima por reserva | 5 | Sistema |
| Reservas pendentes por consumidor | 3 | Sistema |
| Tentativas erradas de código | 5 em 10 min → bloqueio de 10 min | Sistema |
| Janela de contagem de faltas | 30 dias | Sistema |
| Faltas para suspensão | 3 | Sistema |
| Suspensão (1ª / reincidência em 90 dias) | 7 dias / 30 dias | Sistema |
| Raio padrão da vitrine | 5 km | Sistema |
| Aviso antes de expirar | 30 min | Sistema |
| Ponto de corte para doação | 2 h antes do fechamento no último dia | Loja |
| Divergências para análise da loja | 3 em 30 dias | Sistema |
| Alertas por interesse | máx. 3 por dia | Sistema |

---

## 16. Pontos em aberto

- [ ] Planos e valores da assinatura para lojas (fora do MVP).
- [ ] Horários especiais: feriados e dias com horário reduzido.
- [ ] Liberar bebidas alcoólicas (exige confirmação de idade).
- [ ] Carrinho com vários produtos da mesma loja numa só reserva.
- [ ] Mais de um estabelecimento por conta (redes e filiais).
- [ ] Leitura do QR Code pela câmera no painel do lojista.

---

> Este documento não é assessoria jurídica. As citações legais servem de referência para o desenho das regras; os Termos de Uso devem ser revisados por um profissional antes do lançamento.
