# Crud Papelaria

Sistema desktop para gerenciamento de uma papelaria, feito em C# Windows Forms (.NET 8) com banco MySQL.

## Descrição

A papelaria vende material escolar, material de escritório, informática, livros, cadernos, canetas, impressoras e cartuchos.
O sistema permite cadastrar clientes, produtos, categorias, fornecedores e usuários, controlar o estoque (entradas, saídas e histórico),
registrar vendas com baixa automática no estoque, fazer pedidos de compra para fornecedores, cadastrar promoções e consultar relatórios.

## Objetivo

Trabalho final da disciplina. A ideia foi juntar num sistema só o que vimos durante o semestre: modelagem do banco (MER e modelo físico),
MySQL, C# com Windows Forms, orientação a objetos, DAO, CRUDs, relacionamentos N:N, transações, controle de estoque e vendas.

## Integrantes

| Nome | RA |
|------|----|
| Alexandre | 924109949 |
| Arthur | 924104747 |
| Érico | 924110189 |
| Gustavo | 924100985 |

## Tecnologias

- C# / .NET 8 (Windows Forms)
- MySQL 8
- MySql.Data (pacote NuGet para conexão)
- System.Configuration.ConfigurationManager (leitura do App.config)
- Git e GitHub

## Funcionalidades

- Login de usuário
- CRUD de clientes, produtos, fornecedores, categorias e usuários
- Pesquisa de clientes e produtos, filtro de produtos por categoria
- Controle de estoque com movimentação de entrada e saída
- Consulta de produtos com estoque baixo (aparecem em vermelho)
- Registro de venda com cálculo automático do total e baixa no estoque
- Histórico de vendas e relatório de vendas
- Tela principal com menu e dashboard

Extras:

- Dashboard com indicadores e gráfico de vendas dos últimos 7 dias
- Permissões por perfil (ADMIN, VENDEDOR e ESTOQUISTA)
- Exportação dos relatórios para PDF e Excel (CSV)
- Promoções por período com desconto aplicado na venda
- Pedidos de compra (ao receber o pedido os itens entram no estoque)
- Cancelamento de venda devolvendo os itens ao estoque
- Auditoria das operações
- Tema visual próprio

### Permissões

| Tela | ADMIN | VENDEDOR | ESTOQUISTA |
|---|:-:|:-:|:-:|
| Nova venda, clientes | Sim | Sim | Não |
| Histórico de vendas, consulta de estoque | Sim | Sim | Sim |
| Movimentar estoque, produtos, categorias, fornecedores, pedidos de compra | Sim | Não | Sim |
| Relatório de vendas | Sim | Sim | Não |
| Usuários, promoções, auditoria, cancelar venda | Sim | Não | Não |

## Banco de dados

O banco tem 15 tabelas e 4 relacionamentos N:N. O MER, o modelo físico, o dicionário de dados e as decisões de modelagem estão no
PDF: [docs/Modelagem_MER_Modelo_Fisico.pdf](docs/Modelagem_MER_Modelo_Fisico.pdf)

Relacionamentos N:N:

| Relacionamento | Tabela | Atributos |
|---|---|---|
| Venda x Produto | `itens_venda` | quantidade, preço unitário, desconto, subtotal |
| Fornecedor x Produto | `produto_fornecedor` | preço de compra, prazo de entrega |
| Promoção x Produto | `promocao_produto` | percentual de desconto |
| Pedido de Compra x Produto | `itens_pedido_compra` | quantidade, custo unitário, subtotal |

### MER

```mermaid
flowchart LR
    CAT["<b>CATEGORIA</b><br/>● id_categoria<br/>○ nome<br/>○ descricao"]:::ent
    PROD["<b>PRODUTO</b><br/>● id_produto<br/>○ codigo_barras<br/>○ nome<br/>○ descricao<br/>○ preco_custo<br/>○ preco_venda<br/>○ unidade<br/>○ ativo"]:::ent
    EST["<b>ESTOQUE</b><br/>● id_produto<br/>○ quantidade<br/>○ estoque_minimo<br/>○ localizacao"]:::ent
    FORN["<b>FORNECEDOR</b><br/>● id_fornecedor<br/>○ razao_social<br/>○ nome_fantasia<br/>○ cnpj<br/>○ telefone<br/>○ email<br/>○ contato"]:::ent
    PROMO["<b>PROMOÇÃO</b><br/>● id_promocao<br/>○ nome<br/>○ descricao<br/>○ data_inicio<br/>○ data_fim<br/>○ ativa"]:::ent
    CLI["<b>CLIENTE</b><br/>● id_cliente<br/>○ nome<br/>○ cpf_cnpj<br/>○ telefone<br/>○ email<br/>○ endereco<br/>○ cidade<br/>○ uf"]:::ent
    VEN["<b>VENDA</b><br/>● id_venda<br/>○ data_venda<br/>○ forma_pagamento<br/>○ subtotal<br/>○ desconto<br/>○ valor_total<br/>○ status"]:::ent
    PED["<b>PEDIDO DE COMPRA</b><br/>● id_pedido<br/>○ data_pedido<br/>○ data_recebimento<br/>○ status<br/>○ valor_total<br/>○ observacao"]:::ent
    USU["<b>USUÁRIO</b><br/>● id_usuario<br/>○ nome<br/>○ login<br/>○ senha_hash<br/>○ perfil<br/>○ ativo"]:::ent
    MOV["<b>MOVIMENTAÇÃO<br/>DE ESTOQUE</b><br/>● id_movimentacao<br/>○ tipo<br/>○ quantidade<br/>○ motivo<br/>○ data_movimentacao"]:::ent
    AUD["<b>AUDITORIA</b><br/>● id_auditoria<br/>○ acao<br/>○ tabela<br/>○ id_registro<br/>○ detalhes<br/>○ data_hora"]:::ent
    R1{"classifica"}:::rel
    CAT ---|"(1,1)"| R1 ---|"(0,N)"| PROD
    R2{"possui"}:::rel
    PROD ---|"(1,1)"| R2 ---|"(1,1)"| EST
    R3{"fornece<br/><i>preco_compra, prazo_entrega</i>"}:::nn
    FORN ---|"(0,N)"| R3 ---|"(0,N)"| PROD
    R4{"inclui<br/><i>percentual_desconto</i>"}:::nn
    PROMO ---|"(1,N)"| R4 ---|"(0,N)"| PROD
    R5{"contém<br/><i>quantidade, preco_unitario,<br/>desconto_item, subtotal</i>"}:::nn
    VEN ---|"(1,N)"| R5 ---|"(0,N)"| PROD
    R6{"compõe<br/><i>quantidade, custo_unitario, subtotal</i>"}:::nn
    PED ---|"(1,N)"| R6 ---|"(0,N)"| PROD
    R7{"realiza"}:::rel
    CLI ---|"(0,1)"| R7 ---|"(0,N)"| VEN
    R8{"registra"}:::rel
    USU ---|"(1,1)"| R8 ---|"(0,N)"| VEN
    R9{"atende"}:::rel
    FORN ---|"(1,1)"| R9 ---|"(0,N)"| PED
    R10{"emite"}:::rel
    USU ---|"(1,1)"| R10 ---|"(0,N)"| PED
    R11{"movimenta"}:::rel
    PROD ---|"(1,1)"| R11 ---|"(0,N)"| MOV
    R12{"executa"}:::rel
    USU ---|"(1,1)"| R12 ---|"(0,N)"| MOV
    R13{"origina"}:::rel
    VEN ---|"(0,1)"| R13 ---|"(0,N)"| MOV
    R14{"origina"}:::rel
    PED ---|"(0,1)"| R14 ---|"(0,N)"| MOV
    R15{"gera"}:::rel
    USU ---|"(0,1)"| R15 ---|"(0,N)"| AUD
    classDef ent fill:#eff6ff,stroke:#1e40af,stroke-width:2px,color:#0f172a,text-align:left
    classDef rel fill:#fef9c3,stroke:#a16207,color:#0f172a
    classDef nn fill:#fde68a,stroke:#b45309,stroke-width:2px,color:#0f172a
```

### Modelo físico

```mermaid
erDiagram
    categorias ||--o{ produtos : "classifica"
    produtos ||--|| estoque : "possui saldo"
    produtos ||--o{ produto_fornecedor : "fornecido"
    fornecedores ||--o{ produto_fornecedor : "fornece"
    promocoes ||--|{ promocao_produto : "inclui"
    produtos ||--o{ promocao_produto : "participa"
    clientes |o--o{ vendas : "realiza"
    usuarios ||--o{ vendas : "registra"
    vendas ||--|{ itens_venda : "contem"
    produtos ||--o{ itens_venda : "vendido"
    fornecedores ||--o{ pedidos_compra : "atende"
    usuarios ||--o{ pedidos_compra : "emite"
    pedidos_compra ||--|{ itens_pedido_compra : "contem"
    produtos ||--o{ itens_pedido_compra : "comprado"
    produtos ||--o{ movimentacoes_estoque : "movimenta"
    usuarios ||--o{ movimentacoes_estoque : "executa"
    vendas |o--o{ movimentacoes_estoque : "origina"
    pedidos_compra |o--o{ movimentacoes_estoque : "origina"
    usuarios |o--o{ auditoria : "gera"
    usuarios {
        INT id_usuario PK
        VARCHAR nome  "(100) NOT NULL"
        VARCHAR login UK "(50) NOT NULL"
        CHAR senha_hash  "(64) NOT NULL"
        ENUM perfil  "enum NOT NULL"
        TINYINT ativo  "(1) NOT NULL"
        DATETIME criado_em  "NOT NULL"
    }
    clientes {
        INT id_cliente PK
        VARCHAR nome  "(120) NOT NULL"
        VARCHAR cpf_cnpj UK "(18)"
        VARCHAR telefone  "(20)"
        VARCHAR email  "(120)"
        VARCHAR endereco  "(200)"
        VARCHAR cidade  "(80)"
        CHAR uf  "(2)"
        TINYINT ativo  "(1) NOT NULL"
        DATETIME criado_em  "NOT NULL"
    }
    categorias {
        INT id_categoria PK
        VARCHAR nome UK "(60) NOT NULL"
        VARCHAR descricao  "(200)"
    }
    fornecedores {
        INT id_fornecedor PK
        VARCHAR razao_social  "(150) NOT NULL"
        VARCHAR nome_fantasia  "(150)"
        VARCHAR cnpj UK "(18) NOT NULL"
        VARCHAR telefone  "(20)"
        VARCHAR email  "(120)"
        VARCHAR contato  "(100)"
        TINYINT ativo  "(1) NOT NULL"
    }
    produtos {
        INT id_produto PK
        VARCHAR codigo_barras UK "(20)"
        VARCHAR nome  "(120) NOT NULL"
        VARCHAR descricao  "(255)"
        INT id_categoria FK "NOT NULL"
        DECIMAL preco_custo  "(10,2) NOT NULL"
        DECIMAL preco_venda  "(10,2) NOT NULL"
        VARCHAR unidade  "(5) NOT NULL"
        TINYINT ativo  "(1) NOT NULL"
        DATETIME criado_em  "NOT NULL"
    }
    estoque {
        INT id_produto PK,FK
        INT quantidade  "NOT NULL"
        INT estoque_minimo  "NOT NULL"
        VARCHAR localizacao  "(50)"
        DATETIME atualizado_em  "NOT NULL"
    }
    produto_fornecedor {
        INT id_produto PK,FK
        INT id_fornecedor PK,FK
        DECIMAL preco_compra  "(10,2) NOT NULL"
        INT prazo_entrega 
    }
    promocoes {
        INT id_promocao PK
        VARCHAR nome  "(100) NOT NULL"
        VARCHAR descricao  "(255)"
        DATE data_inicio  "NOT NULL"
        DATE data_fim  "NOT NULL"
        TINYINT ativa  "(1) NOT NULL"
    }
    promocao_produto {
        INT id_promocao PK,FK
        INT id_produto PK,FK
        DECIMAL percentual_desconto  "(5,2) NOT NULL"
    }
    vendas {
        INT id_venda PK
        INT id_cliente FK
        INT id_usuario FK "NOT NULL"
        DATETIME data_venda  "NOT NULL"
        ENUM forma_pagamento  "enum NOT NULL"
        DECIMAL subtotal  "(10,2) NOT NULL"
        DECIMAL desconto  "(10,2) NOT NULL"
        DECIMAL valor_total  "(10,2) NOT NULL"
        ENUM status  "enum NOT NULL"
    }
    itens_venda {
        INT id_item_venda PK
        INT id_venda FK,UK "NOT NULL"
        INT id_produto FK,UK "NOT NULL"
        INT quantidade  "NOT NULL"
        DECIMAL preco_unitario  "(10,2) NOT NULL"
        DECIMAL desconto_item  "(10,2) NOT NULL"
        DECIMAL subtotal  "(10,2) NOT NULL"
    }
    pedidos_compra {
        INT id_pedido PK
        INT id_fornecedor FK "NOT NULL"
        INT id_usuario FK "NOT NULL"
        DATETIME data_pedido  "NOT NULL"
        DATETIME data_recebimento 
        ENUM status  "enum NOT NULL"
        DECIMAL valor_total  "(10,2) NOT NULL"
        VARCHAR observacao  "(255)"
    }
    itens_pedido_compra {
        INT id_item_pedido PK
        INT id_pedido FK,UK "NOT NULL"
        INT id_produto FK,UK "NOT NULL"
        INT quantidade  "NOT NULL"
        DECIMAL custo_unitario  "(10,2) NOT NULL"
        DECIMAL subtotal  "(10,2) NOT NULL"
    }
    movimentacoes_estoque {
        INT id_movimentacao PK
        INT id_produto FK "NOT NULL"
        INT id_usuario FK "NOT NULL"
        ENUM tipo  "enum NOT NULL"
        INT quantidade  "NOT NULL"
        VARCHAR motivo  "(150) NOT NULL"
        INT id_venda FK
        INT id_pedido FK
        DATETIME data_movimentacao  "NOT NULL"
    }
    auditoria {
        BIGINT id_auditoria PK
        INT id_usuario FK
        VARCHAR acao  "(20) NOT NULL"
        VARCHAR tabela  "(50) NOT NULL"
        INT id_registro 
        VARCHAR detalhes  "(500)"
        DATETIME data_hora  "NOT NULL"
    }
```

### Algumas decisões

- O banco está na 3ª forma normal (ex.: o nome da categoria fica só na tabela `categorias`).
- O estoque ficou numa tabela separada do produto (1:1), e toda alteração de saldo gera um registro em `movimentacoes_estoque`, assim dá pra saber quem mexeu, quando e por quê.
- O preço é gravado no item da venda, então se o preço do produto mudar depois as vendas antigas não são afetadas.
- Venda, cancelamento, recebimento de pedido e cadastro de produto usam transação. Na venda, se algum item não tiver estoque suficiente, nada é gravado.
- Clientes, produtos, fornecedores e usuários têm o campo `ativo` para poder desativar sem apagar o histórico.
- Usamos `CHECK` para não deixar preço ou estoque negativo e `UNIQUE` em login, CPF/CNPJ e código de barras.

## Estrutura do projeto

```
Papelaria.sln
database/papelaria.sql      script do banco com dados de teste
docs/                       PDF da modelagem e screenshots
src/Papelaria/
    App.config              string de conexão
    Program.cs
    Database/               classe de conexão
    Models/                 classes das entidades
    DAO/                    acesso ao banco (SQL parametrizado)
    Forms/                  telas
    Controls/               gráfico de barras do dashboard
    Utils/                  validação, mensagens, sessão, exportação
```

As telas não acessam o banco direto, tudo passa pelas classes DAO. Os cadastros herdam de `FrmCadastroBase`, que já tem os botões
Novo, Salvar, Excluir e a pesquisa.

## Instalação

### Requisitos

- Windows 10 ou 11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [MySQL Server 8](https://dev.mysql.com/downloads/installer/) (o Workbench ajuda, mas é opcional)
- Visual Studio 2022 (opcional, dá pra rodar pelo terminal)

### 1. Baixar o projeto

```bash
git clone https://github.com/aleramos01/Crud-Papelaria.git
cd Crud-Papelaria
```

### 2. Criar o banco

Pelo MySQL Workbench: abrir o arquivo `database/papelaria.sql` (File > Open SQL Script) e executar tudo.

Ou pelo terminal:

```bash
mysql -u root -p --default-character-set=utf8mb4 < database/papelaria.sql
```

O script recria o banco `papelaria` do zero e já insere dados de teste (usuários, produtos, clientes, fornecedores, promoções e algumas vendas).

### 3. Configurar a conexão

No arquivo `src/Papelaria/App.config`, colocar o usuário e a senha do seu MySQL:

```xml
<add name="Papelaria"
     connectionString="Server=localhost;Port=3306;Database=papelaria;Uid=root;Pwd=SUA_SENHA;CharSet=utf8mb4;SslMode=Disabled;AllowPublicKeyRetrieval=True;" />
```

## Execução

No Visual Studio: abrir o `Papelaria.sln` e apertar F5.

Pelo terminal:

```bash
dotnet run --project src/Papelaria
```

Usuários de teste:

| Usuário | Senha | Perfil |
|---|---|---|
| admin | admin123 | ADMIN |
| maria | venda123 | VENDEDOR |
| joao | estoque123 | ESTOQUISTA |

## Screenshots

**Login**

![Login](docs/screenshots/01_login.png)

**Tela principal**

![Dashboard](docs/screenshots/02_dashboard.png)

**Venda**

![Venda](docs/screenshots/06_venda.png)

**Estoque**

![Estoque](docs/screenshots/05_estoque.png)

**Produtos**

![Produtos](docs/screenshots/04_produtos.png)

**Clientes**

![Clientes](docs/screenshots/03_clientes.png)

**Histórico de vendas**

![Histórico](docs/screenshots/07_historico.png)

**Relatório de vendas**

![Relatório](docs/screenshots/08_relatorio.png)

**Pedidos de compra**

![Pedidos](docs/screenshots/09_pedidos.png)

**Promoções**

![Promoções](docs/screenshots/10_promocoes.png)

**Usuários**

![Usuários](docs/screenshots/11_usuarios.png)

**Auditoria**

![Auditoria](docs/screenshots/12_auditoria.png)
