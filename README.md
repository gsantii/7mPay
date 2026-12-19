# 7M Pay

Gateway de pagamentos **fictício** para microempresas, desenvolvido como projeto acadêmico (PIM IV – Análise e Desenvolvimento de Sistemas, UNIP).

## Resumo

A 7M Pay é uma empresa fictícia que permite ao pequeno comércio receber por **Pix, boleto, cartão de débito e cartão de crédito** com taxas fixas e transparentes. O projeto reúne uma **API REST em ASP.NET Core 8 (C#)** com autenticação por chave de API e token JWT, cálculo de taxas, estornos e webhooks assinados; um **banco SQL Server** com procedures, triggers e usuário de acesso restrito; um **site com painel e documentação** da API; e a infraestrutura para rodar tudo em **containers Docker**, com pipeline de **CI/CD no GitHub Actions**.

> ⚠️ Projeto educacional: não processa pagamentos reais. Chaves, senhas e dados de exemplo existem só para demonstração.

## O que tem no repositório

| Pasta / arquivo | Conteúdo |
|---|---|
| `api/` | API REST em ASP.NET Core 8, organizada em camadas |
| `banco/` | Scripts SQL Server: tabelas, procedures, triggers e segurança |
| `site/7mpay-v11.html` | Site, documentação da API e painel (HTML, CSS e JavaScript) |
| `docs/` | Trabalho acadêmico do PIM IV e tutorial/roteiro de apresentação |
| `Dockerfile` e `docker-compose.yml` | Containers da API e do SQL Server |
| `.github/workflows/ci.yml` | Pipeline de CI/CD (build, imagem Docker e deploy no Azure) |

## Funcionalidades

- Criação, consulta, listagem e **estorno** de cobranças (Pix, boleto, débito e crédito em 1, 6 ou 12 parcelas)
- **Cálculo de taxas** por forma de pagamento (tabela abaixo)
- Autenticação por **chave de API** (`sk_test_` / `sk_live_`, guardada como hash SHA-256) e por **token JWT** (senha com PBKDF2)
- **Webhooks** assinados com HMAC-SHA256, com até 3 tentativas
- Limite de **100 requisições por minuto** por IP e respostas de erro padronizadas em JSON
- Banco com **trigger de auditoria**, **bloqueio de exclusão** de cobranças, procedures com transação e usuário com permissões mínimas
- Documentação interativa com **Swagger** (`/swagger`)

### Taxas

| Forma | Taxa |
|---|---|
| Pix | R$ 1,00 |
| Boleto | R$ 2,80 |
| Cartão de débito | 2,50% + R$ 0,60 |
| Cartão de crédito 1x / 6x / 12x | 5,42% / 10,90% / 17,37% + R$ 0,60 |

## Tecnologias

C# · ASP.NET Core 8 (minimal APIs) · Entity Framework Core · SQL Server · JWT · Docker · GitHub Actions · HTML, CSS e JavaScript

## Como rodar

### Opção A – Docker (mais simples)

```bash
docker compose up --build
```

Abra http://localhost:8080/swagger, clique em **Authorize** e use a chave de testes `sk_test_51HqExemplo`.
Na primeira vez é normal a API reiniciar uma ou duas vezes enquanto o SQL Server inicia.

### Opção B – .NET 8 SDK + SQL Server LocalDB (Windows)

```bash
cd api
dotnet run
```

Em modo Development a API cria o banco e os dados de teste sozinha. Depois, execute `banco/02_programacao.sql` (procedures, triggers e usuário restrito) no SSMS ou no Azure Data Studio.
Se preferir criar o banco manualmente, rode `banco/01_schema.sql` primeiro e depois o `02_programacao.sql`.

### Usando o site com a API

1. Suba a API e confirme `http://localhost:8080/saude`.
2. Abra `site/7mpay-v11.html` no navegador e entre com o login de demonstração (usuário `gustavo`, senha `2121`).
3. Abra a aba **Cobranças (API)**: deve aparecer "● conectado". Crie uma cobrança, clique em **Simular pagamento** e depois em **Estornar**.

As demais abas do painel (Dashboard, Pedidos etc.) usam dados de exemplo; só a aba **Cobranças (API)** conversa com a API.

### Testando com curl

```bash
# criar cobrança Pix
curl -X POST http://localhost:8080/v1/cobrancas \
  -H "Authorization: Bearer sk_test_51HqExemplo" -H "Content-Type: application/json" \
  -d '{ "valor": 600.00, "forma": "pix", "descricao": "Pedido #10482" }'

# simular o pagamento (só no ambiente de testes) – troque cob_xxxxxxxx pelo id recebido
curl -X POST http://localhost:8080/v1/cobrancas/cob_xxxxxxxx/pagar \
  -H "Authorization: Bearer sk_test_51HqExemplo"

# login (devolve um token JWT)
curl -X POST http://localhost:8080/v1/auth/entrar -H "Content-Type: application/json" \
  -d '{ "email": "demo@7mpay.com.br", "senha": "demo1234" }'
```

**Valores de teste** (ao simular o pagamento): centavos `,51` = recusado por saldo insuficiente; `,99` = cobrança vence; qualquer outro valor = aprovado.

## Endpoints

| Método | Rota | Descrição |
|---|---|---|
| `GET` | `/saude` | Verificação de saúde da API |
| `POST` | `/v1/auth/entrar` | Login, devolve token JWT |
| `POST` | `/v1/cobrancas` | Cria uma cobrança |
| `GET` | `/v1/cobrancas` | Lista cobranças (filtros `status` e `limite`) |
| `GET` | `/v1/cobrancas/{id}` | Consulta uma cobrança |
| `POST` | `/v1/cobrancas/{id}/pagar` | Simula o pagamento (só ambiente de testes) |
| `POST` | `/v1/cobrancas/{id}/estorno` | Estorna uma cobrança paga |
| `POST` | `/v1/links` | Cria um link de pagamento |

## Arquitetura da API

```
api/
  Program.cs        configuração e pipeline
  Endpoints/        rotas HTTP
  Servicos/         regras de negócio (cobrança, taxas, webhooks)
  Dominio/          entidades
  Dados/            acesso ao banco (EF Core) e dados de teste
  Seguranca/        autenticação, JWT, hash de senha e chaves
```

## CI/CD

O workflow `.github/workflows/ci.yml` compila a API e constrói a imagem Docker a cada push ou pull request na `main`. O job de **deploy** (Azure Container Registry + Azure Container Apps) depende dos secrets `AZURE_CREDENTIALS` e `ACR_NAME`, que precisam ser cadastrados no repositório.

## Limitações

- O aplicativo móvel descrito no trabalho é apenas projeto de telas e fluxo (está em `docs/`), sem código neste repositório.
- Antes de qualquer uso real: troque `Jwt:Chave`, a senha do banco e o segredo do webhook (use variáveis de ambiente ou um cofre de segredos) e remova o modo Development.

## Documentação

- [`docs/PIM_IV_7MPay.docx`](docs/PIM_IV_7MPay.docx) – trabalho completo (empresa, planejamento, arquitetura, banco, nuvem e gestão ágil)
- [`docs/Tutorial_e_Roteiro_7MPay.docx`](docs/Tutorial_e_Roteiro_7MPay.docx) – passo a passo de execução e roteiro de apresentação

## Autores

Gustavo dos Santos Silva – Análise e Desenvolvimento de Sistemas, UNIP
Gabriel Silvio André Marques – Análise e Desenvolvimento de Sistemas, UNIP
