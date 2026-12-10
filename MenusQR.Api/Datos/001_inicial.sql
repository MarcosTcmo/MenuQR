create table usuario (
  id bigint generated always as identity primary key,
  nombre text not null,
  email text not null unique,
  hash_password text not null,
  rol text not null check (rol in ('admin','mesero'))
);

create table mesa (
  id bigint generated always as identity primary key,
  numero int not null unique,
  qr_token text not null unique
);

create table categoria (
  id bigint generated always as identity primary key,
  nombre text not null,
  orden int not null default 0
);

create table producto (
  id bigint generated always as identity primary key,
  categoria_id bigint references categoria(id),
  nombre text not null,
  descripcion text,
  precio_centavos int not null check (precio_centavos >= 0),
  imagen_url text,
  stock int,                       -- null = no se controla stock
  activo boolean not null default true
);

create table asignacion_mesa (
  id bigint generated always as identity primary key,
  mesa_id bigint not null references mesa(id),
  mesero_id bigint not null references usuario(id),
  desde timestamptz not null default now(),
  hasta timestamptz                -- null = vigente
);

create table sesion_mesa (
  id bigint generated always as identity primary key,
  mesa_id bigint not null references mesa(id),
  mesero_id bigint references usuario(id),
  token text not null unique,
  estado text not null default 'abierta'
    check (estado in ('abierta','cuenta_solicitada','pagada','cancelada')),
  abierta_en timestamptz not null default now(),
  cerrada_en timestamptz
);

create table comensal (
  id bigint generated always as identity primary key,
  sesion_id bigint not null references sesion_mesa(id),
  alias text not null
);

create table pedido (
  id bigint generated always as identity primary key,
  sesion_id bigint not null references sesion_mesa(id),
  mesero_id bigint references usuario(id),
  estado text not null default 'enviado'
    check (estado in ('enviado','confirmado','entregado','rechazado')),
  creado_en timestamptz not null default now(),
  confirmado_en timestamptz
);

create table pedido_item (
  id bigint generated always as identity primary key,
  pedido_id bigint not null references pedido(id),
  producto_id bigint not null references producto(id),
  cantidad int not null check (cantidad > 0),
  precio_unitario_centavos int not null,   -- copia del precio al momento de pedir
  nota text
);

create table item_reparto (
  pedido_item_id bigint not null references pedido_item(id),
  comensal_id bigint not null references comensal(id),
  partes int not null default 1 check (partes > 0),
  primary key (pedido_item_id, comensal_id)
);

create table llamado (
  id bigint generated always as identity primary key,
  sesion_id bigint not null references sesion_mesa(id),
  tipo text not null check (tipo in ('mesero','cuenta')),
  creado_en timestamptz not null default now(),
  atendido_en timestamptz
);

create table pago (
  id bigint generated always as identity primary key,
  sesion_id bigint not null references sesion_mesa(id),
  comensal_id bigint references comensal(id),
  mesero_id bigint references usuario(id),
  metodo text not null check (metodo in ('efectivo','debito','credito')),
  monto_centavos int not null check (monto_centavos > 0),
  propina_centavos int not null default 0,
  creado_en timestamptz not null default now()
);

create table movimiento_stock (
  id bigint generated always as identity primary key,
  producto_id bigint not null references producto(id),
  delta int not null,
  motivo text not null,
  creado_en timestamptz not null default now()
);

create index on producto (activo);
create index on pedido (sesion_id);
create index on pago (creado_en);