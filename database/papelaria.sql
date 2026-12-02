-- =====================================================================
--  SISTEMA DE GERENCIAMENTO DE PAPELARIA
--  Script completo do banco de dados (MySQL 8.x)
--  Cria o schema, tabelas, restrições, índices, view e massa de teste.
-- =====================================================================

DROP DATABASE IF EXISTS papelaria;
CREATE DATABASE papelaria
    DEFAULT CHARACTER SET utf8mb4
    DEFAULT COLLATE utf8mb4_0900_ai_ci;
USE papelaria;

-- ---------------------------------------------------------------------
-- 1. USUARIOS  (login e controle de permissões por perfil)
-- ---------------------------------------------------------------------
CREATE TABLE usuarios (
    id_usuario     INT AUTO_INCREMENT PRIMARY KEY,
    nome           VARCHAR(100) NOT NULL,
    login          VARCHAR(50)  NOT NULL,
    senha_hash     CHAR(64)     NOT NULL COMMENT 'SHA-256 em hexadecimal',
    perfil         ENUM('ADMIN','VENDEDOR','ESTOQUISTA') NOT NULL DEFAULT 'VENDEDOR',
    ativo          TINYINT(1)   NOT NULL DEFAULT 1,
    criado_em      DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT uq_usuarios_login UNIQUE (login)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 2. CLIENTES
-- ---------------------------------------------------------------------
CREATE TABLE clientes (
    id_cliente     INT AUTO_INCREMENT PRIMARY KEY,
    nome           VARCHAR(120) NOT NULL,
    cpf_cnpj       VARCHAR(18)  NULL,
    telefone       VARCHAR(20)  NULL,
    email          VARCHAR(120) NULL,
    endereco       VARCHAR(200) NULL,
    cidade         VARCHAR(80)  NULL,
    uf             CHAR(2)      NULL,
    ativo          TINYINT(1)   NOT NULL DEFAULT 1,
    criado_em      DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT uq_clientes_cpf_cnpj UNIQUE (cpf_cnpj),
    INDEX idx_clientes_nome (nome)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 3. CATEGORIAS
-- ---------------------------------------------------------------------
CREATE TABLE categorias (
    id_categoria   INT AUTO_INCREMENT PRIMARY KEY,
    nome           VARCHAR(60)  NOT NULL,
    descricao      VARCHAR(200) NULL,
    CONSTRAINT uq_categorias_nome UNIQUE (nome)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 4. FORNECEDORES
-- ---------------------------------------------------------------------
CREATE TABLE fornecedores (
    id_fornecedor  INT AUTO_INCREMENT PRIMARY KEY,
    razao_social   VARCHAR(150) NOT NULL,
    nome_fantasia  VARCHAR(150) NULL,
    cnpj           VARCHAR(18)  NOT NULL,
    telefone       VARCHAR(20)  NULL,
    email          VARCHAR(120) NULL,
    contato        VARCHAR(100) NULL,
    ativo          TINYINT(1)   NOT NULL DEFAULT 1,
    CONSTRAINT uq_fornecedores_cnpj UNIQUE (cnpj)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 5. PRODUTOS
-- ---------------------------------------------------------------------
CREATE TABLE produtos (
    id_produto     INT AUTO_INCREMENT PRIMARY KEY,
    codigo_barras  VARCHAR(20)   NULL,
    nome           VARCHAR(120)  NOT NULL,
    descricao      VARCHAR(255)  NULL,
    id_categoria   INT           NOT NULL,
    preco_custo    DECIMAL(10,2) NOT NULL DEFAULT 0,
    preco_venda    DECIMAL(10,2) NOT NULL,
    unidade        VARCHAR(5)    NOT NULL DEFAULT 'UN',
    ativo          TINYINT(1)    NOT NULL DEFAULT 1,
    criado_em      DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT uq_produtos_codigo_barras UNIQUE (codigo_barras),
    CONSTRAINT fk_produtos_categoria FOREIGN KEY (id_categoria)
        REFERENCES categorias (id_categoria) ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT ck_produtos_precos CHECK (preco_custo >= 0 AND preco_venda >= 0),
    INDEX idx_produtos_nome (nome)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 6. ESTOQUE  (1:1 com produto - saldo atual e estoque mínimo)
-- ---------------------------------------------------------------------
CREATE TABLE estoque (
    id_produto      INT        PRIMARY KEY,
    quantidade      INT        NOT NULL DEFAULT 0,
    estoque_minimo  INT        NOT NULL DEFAULT 5,
    localizacao     VARCHAR(50) NULL,
    atualizado_em   DATETIME   NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    CONSTRAINT fk_estoque_produto FOREIGN KEY (id_produto)
        REFERENCES produtos (id_produto) ON UPDATE CASCADE ON DELETE CASCADE,
    CONSTRAINT ck_estoque_quantidade CHECK (quantidade >= 0),
    CONSTRAINT ck_estoque_minimo CHECK (estoque_minimo >= 0)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 7. PRODUTO_FORNECEDOR  (N:N  Fornecedor <-> Produto)
-- ---------------------------------------------------------------------
CREATE TABLE produto_fornecedor (
    id_produto       INT           NOT NULL,
    id_fornecedor    INT           NOT NULL,
    preco_compra     DECIMAL(10,2) NOT NULL,
    prazo_entrega    INT           NULL COMMENT 'em dias',
    PRIMARY KEY (id_produto, id_fornecedor),
    CONSTRAINT fk_pf_produto FOREIGN KEY (id_produto)
        REFERENCES produtos (id_produto) ON DELETE CASCADE,
    CONSTRAINT fk_pf_fornecedor FOREIGN KEY (id_fornecedor)
        REFERENCES fornecedores (id_fornecedor) ON DELETE CASCADE
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 8. PROMOCOES
-- ---------------------------------------------------------------------
CREATE TABLE promocoes (
    id_promocao    INT AUTO_INCREMENT PRIMARY KEY,
    nome           VARCHAR(100) NOT NULL,
    descricao      VARCHAR(255) NULL,
    data_inicio    DATE         NOT NULL,
    data_fim       DATE         NOT NULL,
    ativa          TINYINT(1)   NOT NULL DEFAULT 1,
    CONSTRAINT ck_promocoes_periodo CHECK (data_fim >= data_inicio)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 9. PROMOCAO_PRODUTO  (N:N  Promoção <-> Produto)
-- ---------------------------------------------------------------------
CREATE TABLE promocao_produto (
    id_promocao        INT          NOT NULL,
    id_produto         INT          NOT NULL,
    percentual_desconto DECIMAL(5,2) NOT NULL,
    PRIMARY KEY (id_promocao, id_produto),
    CONSTRAINT fk_pp_promocao FOREIGN KEY (id_promocao)
        REFERENCES promocoes (id_promocao) ON DELETE CASCADE,
    CONSTRAINT fk_pp_produto FOREIGN KEY (id_produto)
        REFERENCES produtos (id_produto) ON DELETE CASCADE,
    CONSTRAINT ck_pp_percentual CHECK (percentual_desconto > 0 AND percentual_desconto <= 90)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 10. VENDAS
-- ---------------------------------------------------------------------
CREATE TABLE vendas (
    id_venda         INT AUTO_INCREMENT PRIMARY KEY,
    id_cliente       INT           NULL COMMENT 'NULL = consumidor final',
    id_usuario       INT           NOT NULL,
    data_venda       DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    forma_pagamento  ENUM('DINHEIRO','CARTAO_CREDITO','CARTAO_DEBITO','PIX') NOT NULL,
    subtotal         DECIMAL(10,2) NOT NULL,
    desconto         DECIMAL(10,2) NOT NULL DEFAULT 0,
    valor_total      DECIMAL(10,2) NOT NULL,
    status           ENUM('CONCLUIDA','CANCELADA') NOT NULL DEFAULT 'CONCLUIDA',
    CONSTRAINT fk_vendas_cliente FOREIGN KEY (id_cliente)
        REFERENCES clientes (id_cliente) ON DELETE SET NULL,
    CONSTRAINT fk_vendas_usuario FOREIGN KEY (id_usuario)
        REFERENCES usuarios (id_usuario) ON DELETE RESTRICT,
    CONSTRAINT ck_vendas_valores CHECK (subtotal >= 0 AND desconto >= 0 AND valor_total >= 0),
    INDEX idx_vendas_data (data_venda)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 11. ITENS_VENDA  (N:N  Venda <-> Produto)
-- ---------------------------------------------------------------------
CREATE TABLE itens_venda (
    id_item_venda   INT AUTO_INCREMENT PRIMARY KEY,
    id_venda        INT           NOT NULL,
    id_produto      INT           NOT NULL,
    quantidade      INT           NOT NULL,
    preco_unitario  DECIMAL(10,2) NOT NULL COMMENT 'preço já com desconto de promoção',
    desconto_item   DECIMAL(10,2) NOT NULL DEFAULT 0,
    subtotal        DECIMAL(10,2) NOT NULL,
    CONSTRAINT uq_itens_venda UNIQUE (id_venda, id_produto),
    CONSTRAINT fk_iv_venda FOREIGN KEY (id_venda)
        REFERENCES vendas (id_venda) ON DELETE CASCADE,
    CONSTRAINT fk_iv_produto FOREIGN KEY (id_produto)
        REFERENCES produtos (id_produto) ON DELETE RESTRICT,
    CONSTRAINT ck_iv_quantidade CHECK (quantidade > 0)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 12. PEDIDOS_COMPRA
-- ---------------------------------------------------------------------
CREATE TABLE pedidos_compra (
    id_pedido       INT AUTO_INCREMENT PRIMARY KEY,
    id_fornecedor   INT           NOT NULL,
    id_usuario      INT           NOT NULL,
    data_pedido     DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    data_recebimento DATETIME     NULL,
    status          ENUM('ABERTO','RECEBIDO','CANCELADO') NOT NULL DEFAULT 'ABERTO',
    valor_total     DECIMAL(10,2) NOT NULL DEFAULT 0,
    observacao      VARCHAR(255)  NULL,
    CONSTRAINT fk_pc_fornecedor FOREIGN KEY (id_fornecedor)
        REFERENCES fornecedores (id_fornecedor) ON DELETE RESTRICT,
    CONSTRAINT fk_pc_usuario FOREIGN KEY (id_usuario)
        REFERENCES usuarios (id_usuario) ON DELETE RESTRICT
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 13. ITENS_PEDIDO_COMPRA  (N:N  Pedido de Compra <-> Produto)
-- ---------------------------------------------------------------------
CREATE TABLE itens_pedido_compra (
    id_item_pedido  INT AUTO_INCREMENT PRIMARY KEY,
    id_pedido       INT           NOT NULL,
    id_produto      INT           NOT NULL,
    quantidade      INT           NOT NULL,
    custo_unitario  DECIMAL(10,2) NOT NULL,
    subtotal        DECIMAL(10,2) NOT NULL,
    CONSTRAINT uq_itens_pedido UNIQUE (id_pedido, id_produto),
    CONSTRAINT fk_ipc_pedido FOREIGN KEY (id_pedido)
        REFERENCES pedidos_compra (id_pedido) ON DELETE CASCADE,
    CONSTRAINT fk_ipc_produto FOREIGN KEY (id_produto)
        REFERENCES produtos (id_produto) ON DELETE RESTRICT,
    CONSTRAINT ck_ipc_quantidade CHECK (quantidade > 0)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 14. MOVIMENTACOES_ESTOQUE  (histórico de entradas e saídas)
-- ---------------------------------------------------------------------
CREATE TABLE movimentacoes_estoque (
    id_movimentacao INT AUTO_INCREMENT PRIMARY KEY,
    id_produto      INT          NOT NULL,
    id_usuario      INT          NOT NULL,
    tipo            ENUM('ENTRADA','SAIDA') NOT NULL,
    quantidade      INT          NOT NULL,
    motivo          VARCHAR(150) NOT NULL,
    id_venda        INT          NULL,
    id_pedido       INT          NULL,
    data_movimentacao DATETIME   NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_mov_produto FOREIGN KEY (id_produto)
        REFERENCES produtos (id_produto) ON DELETE CASCADE,
    CONSTRAINT fk_mov_usuario FOREIGN KEY (id_usuario)
        REFERENCES usuarios (id_usuario) ON DELETE RESTRICT,
    CONSTRAINT fk_mov_venda FOREIGN KEY (id_venda)
        REFERENCES vendas (id_venda) ON DELETE SET NULL,
    CONSTRAINT fk_mov_pedido FOREIGN KEY (id_pedido)
        REFERENCES pedidos_compra (id_pedido) ON DELETE SET NULL,
    CONSTRAINT ck_mov_quantidade CHECK (quantidade > 0),
    INDEX idx_mov_data (data_movimentacao)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- 15. AUDITORIA  (registro das operações realizadas no sistema)
-- ---------------------------------------------------------------------
CREATE TABLE auditoria (
    id_auditoria   BIGINT AUTO_INCREMENT PRIMARY KEY,
    id_usuario     INT          NULL,
    acao           VARCHAR(20)  NOT NULL COMMENT 'INSERIR, ALTERAR, EXCLUIR, LOGIN, VENDA...',
    tabela         VARCHAR(50)  NOT NULL,
    id_registro    INT          NULL,
    detalhes       VARCHAR(500) NULL,
    data_hora      DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_auditoria_usuario FOREIGN KEY (id_usuario)
        REFERENCES usuarios (id_usuario) ON DELETE SET NULL,
    INDEX idx_auditoria_data (data_hora)
) ENGINE=InnoDB;

-- ---------------------------------------------------------------------
-- VIEW: produtos com estoque abaixo ou igual ao mínimo
-- ---------------------------------------------------------------------
CREATE VIEW vw_estoque_baixo AS
SELECT p.id_produto, p.nome, c.nome AS categoria,
       e.quantidade, e.estoque_minimo
FROM produtos p
JOIN categorias c ON c.id_categoria = p.id_categoria
JOIN estoque e    ON e.id_produto   = p.id_produto
WHERE p.ativo = 1 AND e.quantidade <= e.estoque_minimo;

-- =====================================================================
--  MASSA DE TESTE
-- =====================================================================

-- Senhas: admin = admin123 | maria = venda123 | joao = estoque123
INSERT INTO usuarios (nome, login, senha_hash, perfil) VALUES
('Administrador',      'admin', SHA2('admin123', 256),   'ADMIN'),
('Maria Souza',        'maria', SHA2('venda123', 256),   'VENDEDOR'),
('João Pereira',       'joao',  SHA2('estoque123', 256), 'ESTOQUISTA');

INSERT INTO categorias (nome, descricao) VALUES
('Material Escolar',     'Lápis, borrachas, réguas, mochilas'),
('Material de Escritório','Grampeadores, clipes, pastas, envelopes'),
('Informática',          'Mouses, teclados, pendrives, cabos'),
('Livros',               'Livros didáticos e literatura'),
('Cadernos',             'Cadernos e blocos de anotação'),
('Canetas',              'Canetas esferográficas, marca-texto, gel'),
('Impressoras',          'Impressoras e multifuncionais'),
('Cartuchos e Toners',   'Suprimentos para impressão');

INSERT INTO fornecedores (razao_social, nome_fantasia, cnpj, telefone, email, contato) VALUES
('Distribuidora Escolar Brasil Ltda', 'EscolarBR',   '11.222.333/0001-44', '(11) 3333-1000', 'vendas@escolarbr.com.br', 'Carlos'),
('Office Supply Comércio S.A.',       'OfficeSup',   '22.333.444/0001-55', '(11) 3333-2000', 'comercial@officesup.com', 'Fernanda'),
('TechInfo Distribuidora Ltda',       'TechInfo',    '33.444.555/0001-66', '(21) 3333-3000', 'contato@techinfo.com.br', 'Ricardo'),
('Editora Saber Ltda',                'Editora Saber','44.555.666/0001-77', '(31) 3333-4000', 'pedidos@saber.com.br',   'Juliana');

INSERT INTO produtos (codigo_barras, nome, descricao, id_categoria, preco_custo, preco_venda, unidade) VALUES
('7891000000011', 'Lápis Preto Nº2',                 'Lápis grafite HB',               1,  0.60,   1.50, 'UN'),
('7891000000028', 'Borracha Branca',                 'Borracha macia',                 1,  0.40,   1.20, 'UN'),
('7891000000035', 'Régua 30cm',                      'Régua acrílica transparente',    1,  1.20,   3.50, 'UN'),
('7891000000042', 'Mochila Escolar',                 'Mochila com 2 compartimentos',   1, 45.00,  89.90, 'UN'),
('7891000000059', 'Grampeador 26/6',                 'Grampeador de mesa',             2,  9.00,  19.90, 'UN'),
('7891000000066', 'Caixa de Clipes 2/0',             'Caixa com 100 clipes',           2,  2.00,   4.90, 'CX'),
('7891000000073', 'Pasta Catálogo',                  'Pasta com 50 plásticos',         2,  8.00,  16.90, 'UN'),
('7891000000080', 'Mouse Óptico USB',                'Mouse 1000 DPI',                 3, 12.00,  29.90, 'UN'),
('7891000000097', 'Teclado USB ABNT2',               'Teclado padrão brasileiro',      3, 25.00,  54.90, 'UN'),
('7891000000103', 'Pendrive 32GB',                   'USB 3.0',                        3, 18.00,  39.90, 'UN'),
('7891000000110', 'Dom Casmurro',                    'Machado de Assis',               4, 10.00,  24.90, 'UN'),
('7891000000127', 'Gramática Escolar',               'Ensino fundamental',             4, 35.00,  69.90, 'UN'),
('7891000000134', 'Caderno 10 Matérias',             '200 folhas capa dura',           5, 12.00,  27.90, 'UN'),
('7891000000141', 'Caderno Brochura 96fls',          'Capa flexível',                  5,  3.50,   8.90, 'UN'),
('7891000000158', 'Caneta Esferográfica Azul',       'Ponta 1.0mm',                    6,  0.80,   2.50, 'UN'),
('7891000000165', 'Marca-texto Amarelo',             'Tinta fluorescente',             6,  1.50,   4.50, 'UN'),
('7891000000172', 'Caneta Gel Preta',                'Ponta 0.7mm',                    6,  1.80,   5.90, 'UN'),
('7891000000189', 'Impressora Jato de Tinta',        'Multifuncional Wi-Fi',           7,320.00, 599.00, 'UN'),
('7891000000196', 'Cartucho Preto 664',              'Rendimento 120 páginas',         8, 35.00,  69.90, 'UN'),
('7891000000202', 'Cartucho Colorido 664',           'Rendimento 100 páginas',         8, 40.00,  79.90, 'UN');

INSERT INTO estoque (id_produto, quantidade, estoque_minimo, localizacao) VALUES
(1, 300, 50, 'A1'), (2, 200, 40, 'A1'), (3, 80, 20, 'A2'), (4, 15, 5, 'B1'),
(5, 25, 10, 'C1'), (6, 60, 15, 'C1'), (7, 4, 10, 'C2'), (8, 35, 10, 'D1'),
(9, 12, 8, 'D1'), (10, 3, 10, 'D2'), (11, 20, 5, 'E1'), (12, 9, 5, 'E1'),
(13, 70, 20, 'F1'), (14, 150, 30, 'F1'), (15, 500, 100, 'G1'), (16, 90, 30, 'G1'),
(17, 25, 30, 'G2'), (18, 2, 3, 'H1'), (19, 18, 10, 'H2'), (20, 6, 10, 'H2');

INSERT INTO produto_fornecedor (id_produto, id_fornecedor, preco_compra, prazo_entrega) VALUES
(1, 1, 0.60, 5), (2, 1, 0.40, 5), (3, 1, 1.20, 5), (4, 1, 45.00, 7),
(5, 2, 9.00, 4), (6, 2, 2.00, 4), (7, 2, 8.00, 4), (15, 1, 0.80, 5),
(15, 2, 0.85, 4), (16, 2, 1.50, 4), (17, 2, 1.80, 4), (13, 1, 12.00, 6),
(14, 1, 3.50, 6), (8, 3, 12.00, 10), (9, 3, 25.00, 10), (10, 3, 18.00, 10),
(18, 3, 320.00, 15), (19, 3, 35.00, 7), (20, 3, 40.00, 7),
(11, 4, 10.00, 12), (12, 4, 35.00, 12);

INSERT INTO clientes (nome, cpf_cnpj, telefone, email, endereco, cidade, uf) VALUES
('Ana Clara Lima',        '123.456.789-01', '(11) 98888-1111', 'ana.lima@email.com',     'Rua das Flores, 100',   'São Paulo',      'SP'),
('Bruno Henrique Costa',  '234.567.890-12', '(11) 98888-2222', 'bruno.costa@email.com',  'Av. Paulista, 1500',    'São Paulo',      'SP'),
('Carla Mendes',          '345.678.901-23', '(21) 97777-3333', 'carla.mendes@email.com', 'Rua do Catete, 45',     'Rio de Janeiro', 'RJ'),
('Diego Alves',           '456.789.012-34', '(31) 96666-4444', 'diego.alves@email.com',  'Rua da Bahia, 900',     'Belo Horizonte', 'MG'),
('Colégio Aprender Ltda', '55.666.777/0001-88', '(11) 3222-5555', 'compras@aprender.edu.br','Rua Escola, 10',     'Campinas',       'SP'),
('Eduarda Ribeiro',       '567.890.123-45', '(41) 95555-6666', 'eduarda.r@email.com',    'Rua XV de Novembro, 30','Curitiba',       'PR');

INSERT INTO promocoes (nome, descricao, data_inicio, data_fim, ativa) VALUES
('Volta às Aulas',      'Descontos em material escolar e cadernos', DATE_SUB(CURDATE(), INTERVAL 10 DAY), DATE_ADD(CURDATE(), INTERVAL 30 DAY), 1),
('Semana da Informática','Periféricos com desconto',                DATE_SUB(CURDATE(), INTERVAL 2 DAY),  DATE_ADD(CURDATE(), INTERVAL 5 DAY),  1),
('Black Friday (encerrada)','Promoção já finalizada',              DATE_SUB(CURDATE(), INTERVAL 40 DAY), DATE_SUB(CURDATE(), INTERVAL 35 DAY), 1);

INSERT INTO promocao_produto (id_promocao, id_produto, percentual_desconto) VALUES
(1, 4, 10.00), (1, 13, 15.00), (1, 14, 10.00),
(2, 8, 20.00), (2, 9, 10.00),
(3, 18, 25.00);

-- Vendas de demonstração distribuídas nos últimos dias (para dashboard e relatórios)
INSERT INTO vendas (id_cliente, id_usuario, data_venda, forma_pagamento, subtotal, desconto, valor_total) VALUES
(1,    2, DATE_SUB(NOW(), INTERVAL 6 DAY), 'PIX',            33.40, 0.00, 33.40),
(2,    2, DATE_SUB(NOW(), INTERVAL 5 DAY), 'CARTAO_CREDITO', 84.80, 0.00, 84.80),
(NULL, 2, DATE_SUB(NOW(), INTERVAL 4 DAY), 'DINHEIRO',       12.50, 0.00, 12.50),
(5,    1, DATE_SUB(NOW(), INTERVAL 3 DAY), 'PIX',           250.00,10.00,240.00),
(3,    2, DATE_SUB(NOW(), INTERVAL 2 DAY), 'CARTAO_DEBITO',  69.90, 0.00, 69.90),
(4,    2, DATE_SUB(NOW(), INTERVAL 1 DAY), 'CARTAO_CREDITO',599.00, 0.00,599.00),
(NULL, 1, NOW(),                           'DINHEIRO',       23.20, 0.00, 23.20);

INSERT INTO itens_venda (id_venda, id_produto, quantidade, preco_unitario, desconto_item, subtotal) VALUES
(1, 13, 1, 27.90, 0, 27.90), (1, 15, 2, 2.50, 0, 5.00),  (1, 2, 1, 0.50, 0.70, 0.50),
(2, 8, 1, 29.90, 0, 29.90),  (2, 9, 1, 54.90, 0, 54.90),
(3, 15, 5, 2.50, 0, 12.50),
(4, 1, 100, 1.50, 0, 150.00),(4, 14, 10, 8.90, 0, 89.00),(4, 3, 3, 3.50, 0, 10.50),(4, 2, 1, 0.50, 0.70, 0.50),
(5, 19, 1, 69.90, 0, 69.90),
(6, 18, 1, 599.00, 0, 599.00),
(7, 16, 2, 4.50, 0, 9.00),   (7, 17, 2, 5.90, 0, 11.80), (7, 1, 1, 2.40, 0, 2.40);

INSERT INTO pedidos_compra (id_fornecedor, id_usuario, data_pedido, data_recebimento, status, valor_total, observacao) VALUES
(1, 3, DATE_SUB(NOW(), INTERVAL 15 DAY), DATE_SUB(NOW(), INTERVAL 10 DAY), 'RECEBIDO', 180.00, 'Reposição volta às aulas'),
(3, 3, DATE_SUB(NOW(), INTERVAL 2 DAY),  NULL,                             'ABERTO',   420.00, 'Reposição de pendrives e cartuchos');

INSERT INTO itens_pedido_compra (id_pedido, id_produto, quantidade, custo_unitario, subtotal) VALUES
(1, 1, 200, 0.60, 120.00), (1, 2, 150, 0.40, 60.00),
(2, 10, 15, 18.00, 270.00), (2, 20, 3, 40.00, 120.00), (2, 19, 1, 30.00, 30.00);

INSERT INTO movimentacoes_estoque (id_produto, id_usuario, tipo, quantidade, motivo, id_venda, id_pedido, data_movimentacao) VALUES
(1, 3, 'ENTRADA', 200, 'Recebimento do pedido de compra #1', NULL, 1, DATE_SUB(NOW(), INTERVAL 10 DAY)),
(2, 3, 'ENTRADA', 150, 'Recebimento do pedido de compra #1', NULL, 1, DATE_SUB(NOW(), INTERVAL 10 DAY)),
(13,2, 'SAIDA', 1,   'Venda #1', 1, NULL, DATE_SUB(NOW(), INTERVAL 6 DAY)),
(15,2, 'SAIDA', 2,   'Venda #1', 1, NULL, DATE_SUB(NOW(), INTERVAL 6 DAY)),
(8, 2, 'SAIDA', 1,   'Venda #2', 2, NULL, DATE_SUB(NOW(), INTERVAL 5 DAY)),
(9, 2, 'SAIDA', 1,   'Venda #2', 2, NULL, DATE_SUB(NOW(), INTERVAL 5 DAY)),
(15,2, 'SAIDA', 5,   'Venda #3', 3, NULL, DATE_SUB(NOW(), INTERVAL 4 DAY)),
(1, 1, 'SAIDA', 100, 'Venda #4', 4, NULL, DATE_SUB(NOW(), INTERVAL 3 DAY)),
(14,1, 'SAIDA', 10,  'Venda #4', 4, NULL, DATE_SUB(NOW(), INTERVAL 3 DAY)),
(19,2, 'SAIDA', 1,   'Venda #5', 5, NULL, DATE_SUB(NOW(), INTERVAL 2 DAY)),
(18,2, 'SAIDA', 1,   'Venda #6', 6, NULL, DATE_SUB(NOW(), INTERVAL 1 DAY)),
(7, 3, 'SAIDA', 2,   'Avaria - plásticos rasgados', NULL, NULL, DATE_SUB(NOW(), INTERVAL 1 DAY));

INSERT INTO auditoria (id_usuario, acao, tabela, id_registro, detalhes) VALUES
(1, 'CARGA', 'sistema', NULL, 'Massa de teste carregada pelo script de criação');
