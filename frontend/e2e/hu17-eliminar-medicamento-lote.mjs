import { chromium } from 'playwright';
import { execSync } from 'node:child_process';
import { mkdirSync } from 'node:fs';

const URL = 'http://localhost:4200';
const API = process.env.API ?? 'http://localhost:5080';
const CONTRASENIA_ADMIN = process.env.CONTRASENIA ?? 'Prueba123!';
const CONTRASENIA = 'Farmacia#2026';
const MYSQL = process.env.MYSQL ?? 'mysql -h127.0.0.1 -uroot -proot -N etbotfarma';
const CARPETA = 'e2e/capturas';
mkdirSync(CARPETA, { recursive: true });

const SUFIJO = Date.now().toString(36);
const NOMBRE_LOTES = `E2E Elimina Lote ${SUFIJO}`;
const NOMBRE_MED = `E2E Elimina Med ${SUFIJO}`;
const NOMBRE_VACIO = `E2E Elimina Vacio ${SUFIJO}`;
const LOTE_A = `A-${SUFIJO}`;
const LOTE_B = `B-${SUFIJO}`;
const LOTE_C = `C-${SUFIJO}`;
const LOTE_M1 = `M1-${SUFIJO}`;
const LOTE_M2 = `M2-${SUFIJO}`;
const LOTE_M3 = `M3-${SUFIJO}`;
const LOTE_V = `V-${SUFIJO}`;
const EMPLEADO = `e2e.elimina.mc.${SUFIJO}`;
const MOTIVO = `Retirado por proveedor ${SUFIJO}`;

let fallas = 0;
function revisar(descripcion, condicion) {
  console.log(`${condicion ? 'OK   ' : 'FALLA'}  ${descripcion}`);
  if (!condicion) fallas++;
}

function consultar(sql) {
  return execSync(`${MYSQL} -e "${sql}"`).toString().trim();
}

function crearMedicamento(nombre) {
  return consultar(
    `INSERT INTO medicamento (nombre_comercial, nombre_sustancia, presentacion, concentracion, es_controlado, stock_minimo, activo, fecha_registro) VALUES ('${nombre}', 'Sustancia E2E', 'Tabletas', '500 mg', 0, 0, 1, NOW()); SELECT LAST_INSERT_ID();`,
  );
}

function insertarLote(idMedicamento, numero, caducidad, stock) {
  consultar(
    `INSERT INTO lote (id_medicamento, numero_lote, fecha_caducidad, stock, fecha_entrada) VALUES (${idMedicamento}, '${numero}', ${caducidad}, ${stock}, DATE_SUB(CURDATE(), INTERVAL 1 YEAR));`,
  );
}

const idLotes = crearMedicamento(NOMBRE_LOTES);
insertarLote(idLotes, LOTE_A, 'DATE_ADD(CURDATE(), INTERVAL 24 MONTH)', 10);
insertarLote(idLotes, LOTE_B, 'DATE_ADD(CURDATE(), INTERVAL 18 MONTH)', 7);
insertarLote(idLotes, LOTE_C, 'DATE_SUB(CURDATE(), INTERVAL 5 DAY)', 0);

const idMed = crearMedicamento(NOMBRE_MED);
insertarLote(idMed, LOTE_M1, 'DATE_ADD(CURDATE(), INTERVAL 24 MONTH)', 12);
insertarLote(idMed, LOTE_M2, 'DATE_SUB(CURDATE(), INTERVAL 10 DAY)', 8);
insertarLote(idMed, LOTE_M3, 'DATE_ADD(CURDATE(), INTERVAL 30 MONTH)', 0);

const idVacio = crearMedicamento(NOMBRE_VACIO);
insertarLote(idVacio, LOTE_V, 'DATE_ADD(CURDATE(), INTERVAL 24 MONTH)', 0);

const idLote = (lote) => consultar(`SELECT id_lote FROM lote WHERE numero_lote = '${lote}'`);
const activoLote = (lote) => consultar(`SELECT CAST(activo AS UNSIGNED) FROM lote WHERE numero_lote = '${lote}'`);
const stockLote = (lote) => consultar(`SELECT stock FROM lote WHERE numero_lote = '${lote}'`);
const activoMed = (id) => consultar(`SELECT CAST(activo AS UNSIGNED) FROM medicamento WHERE id_medicamento = ${id}`);
const bajasDe = (id) =>
  Number(consultar(`SELECT COUNT(*) FROM movimiento m JOIN detalle_movimiento d ON d.id_movimiento = m.id_movimiento WHERE d.id_medicamento = ${id} AND m.tipo = 'BAJA'`));
const motivosDe = (id) =>
  consultar(`SELECT DISTINCT m.motivo FROM movimiento m JOIN detalle_movimiento d ON d.id_movimiento = m.id_movimiento WHERE d.id_medicamento = ${id} AND m.tipo = 'BAJA'`);

const admin = await (async () => {
  const login = await fetch(`${API}/api/sesiones/iniciar`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ nombreUsuario: 'admin', contrasenia: CONTRASENIA_ADMIN }),
  });
  return login.headers.getSetCookie()[0].split(';')[0];
})();

await fetch(`${API}/api/usuarios`, {
  method: 'POST',
  headers: { 'Content-Type': 'application/json', Cookie: admin },
  body: JSON.stringify({
    nombre: 'Rosa', apellidos: 'Elimina E2E', nombreUsuario: EMPLEADO, correo: `${EMPLEADO}@etbotfarma.test`,
    telefono: '5500000017', contrasenia: CONTRASENIA, idRol: 2,
  }),
});

async function iniciarSesion(navegador, usuario, contrasenia) {
  const contexto = await navegador.newContext({ viewport: { width: 1280, height: 900 } });
  const pagina = await contexto.newPage();
  await pagina.goto(`${URL}/iniciar-sesion`);
  await pagina.fill('#nombreUsuario', usuario);
  await pagina.fill('#contrasenia', contrasenia);
  await pagina.click('button[type=submit]');
  await pagina.waitForURL('**/inicio', { timeout: 15000 });
  return { contexto, pagina };
}

async function abrirInventario(pagina, termino) {
  await pagina.goto(`${URL}/inventario`);
  await pagina.getByLabel('Buscar medicamento').waitFor({ timeout: 10000 });
  await pagina.getByLabel('Buscar medicamento').fill(termino);
  await pagina.waitForTimeout(1200);
}

async function aparece(pagina, texto, tiempo = 5000) {
  try {
    await pagina.getByText(texto).first().waitFor({ timeout: tiempo });
    return true;
  } catch {
    return false;
  }
}

const filaDe = (pagina, lote) => pagina.getByRole('row').filter({ hasText: lote });
const dialogoMotivo = (pagina, titulo) => pagina.getByRole('dialog', { name: titulo, exact: true });
const dialogoConfirmar = (pagina, titulo) => pagina.getByRole('dialog', { name: titulo, exact: true });

const navegador = await chromium.launch();

{
  const { contexto, pagina } = await iniciarSesion(navegador, EMPLEADO, CONTRASENIA);
  await abrirInventario(pagina, NOMBRE_LOTES);
  await filaDe(pagina, LOTE_A).waitFor({ timeout: 10000 });

  revisar('1. Un empleado ve solo el botón "Eliminar medicamento" (no hay botón para eliminar un lote suelto)',
    (await filaDe(pagina, LOTE_A).getByRole('button', { name: /Eliminar el medicamento/ }).count()) === 1
    && (await pagina.getByRole('button', { name: /Eliminar el lote/ }).count()) === 0);
  await pagina.screenshot({ path: `${CARPETA}/hu17-1-botones.png`, fullPage: true });

  await filaDe(pagina, LOTE_A).getByRole('button', { name: /Eliminar el medicamento/ }).click();
  const dialogo = dialogoMotivo(pagina, 'Eliminar medicamento');
  await dialogo.waitFor({ timeout: 5000 });
  await pagina.getByText('Se eliminarán el medicamento').first().waitFor({ timeout: 5000 });
  const textoAviso = await dialogo.innerText();
  revisar('2. El aviso cuenta los 3 lotes (incluido el de 0 unidades), las 17 unidades y avisa de la baja en la bitácora',
    textoAviso.includes('3 lotes') && textoAviso.includes('17 unidades') && textoAviso.includes('bitácora'));
  await pagina.screenshot({ path: `${CARPETA}/hu17-2-aviso.png`, fullPage: true });

  await dialogo.getByRole('button', { name: 'Continuar' }).click();
  revisar('3a. Sin motivo no se avanza', await aparece(pagina, 'El motivo es obligatorio'));
  await pagina.locator('#motivo-eliminacion').fill(MOTIVO);
  await dialogo.getByRole('button', { name: 'Continuar' }).click();
  revisar('3b. Sin escribir el nombre comercial no se avanza',
    await aparece(pagina, 'El nombre escrito no coincide con el nombre comercial'));
  await pagina.locator('#nombre-eliminacion').fill('otro nombre');
  await dialogo.getByRole('button', { name: 'Continuar' }).click();
  revisar('3c. Un nombre distinto tampoco avanza',
    await aparece(pagina, 'El nombre escrito no coincide con el nombre comercial'));
  await pagina.locator('#nombre-eliminacion').fill(NOMBRE_LOTES.toUpperCase());
  await dialogo.getByRole('button', { name: 'Continuar' }).click();
  const confirmar = dialogoConfirmar(pagina, '¿Eliminar el medicamento?');
  await confirmar.waitFor({ timeout: 5000 });

  await confirmar.getByRole('button', { name: 'Cancelar' }).click();
  await pagina.waitForTimeout(500);
  revisar('4. Cancelar no elimina nada', activoMed(idLotes) === '1' && activoLote(LOTE_A) === '1'
    && stockLote(LOTE_A) === '10' && (await filaDe(pagina, LOTE_A).count()) === 1);

  await filaDe(pagina, LOTE_A).getByRole('button', { name: /Eliminar el medicamento/ }).click();
  await dialogo.waitFor({ timeout: 5000 });
  await pagina.getByText('Se eliminarán el medicamento').first().waitFor({ timeout: 5000 });
  await pagina.locator('#motivo-eliminacion').fill(MOTIVO);
  await pagina.locator('#nombre-eliminacion').fill(NOMBRE_LOTES);
  await dialogo.getByRole('button', { name: 'Continuar' }).click();
  await confirmar.waitFor({ timeout: 5000 });
  await pagina.screenshot({ path: `${CARPETA}/hu17-3-confirmar.png`, fullPage: true });
  await confirmar.getByRole('button', { name: 'Eliminar' }).dblclick();

  revisar('5a. Se muestra "Medicamento eliminado"', await aparece(pagina, 'Medicamento eliminado'));
  await pagina.waitForTimeout(1500);
  revisar('5b. Todas sus filas desaparecen del inventario',
    (await filaDe(pagina, LOTE_A).count()) === 0 && (await filaDe(pagina, LOTE_B).count()) === 0);
  revisar('5c. Medicamento y los 3 lotes quedan inactivos, sin borrarse de la base',
    activoMed(idLotes) === '0' && activoLote(LOTE_A) === '0' && activoLote(LOTE_B) === '0' && activoLote(LOTE_C) === '0'
    && consultar(`SELECT COUNT(*) FROM lote WHERE id_medicamento = ${idLotes}`) === '3');
  revisar('5d. Se registra una sola baja de 17 unidades con el motivo (aunque se haga doble clic)',
    consultar(`SELECT COUNT(*) FROM movimiento m WHERE m.tipo = 'BAJA' AND m.id_movimiento IN (SELECT id_movimiento FROM detalle_movimiento WHERE id_medicamento = ${idLotes})`) === '1'
    && motivosDe(idLotes) === MOTIVO
    && consultar(`SELECT SUM(cantidad_total) FROM movimiento m WHERE m.tipo = 'BAJA' AND m.id_movimiento IN (SELECT id_movimiento FROM detalle_movimiento WHERE id_medicamento = ${idLotes})`) === '17');
  revisar('5e. La auditoría registra una sola eliminación',
    consultar(`SELECT COUNT(*) FROM auditoria WHERE accion = 'ELIMINAR MEDICAMENTO' AND id_registro = ${idLotes}`) === '1');
  await pagina.screenshot({ path: `${CARPETA}/hu17-4-eliminado.png`, fullPage: true });

  await contexto.close();
}

{
  const { contexto, pagina } = await iniciarSesion(navegador, 'admin', CONTRASENIA_ADMIN);
  await abrirInventario(pagina, NOMBRE_MED);
  await filaDe(pagina, LOTE_M1).waitFor({ timeout: 10000 });

  let fallosSimulados = 0;
  await pagina.route('**/resumen-eliminacion', (ruta) => {
    if (fallosSimulados === 0) {
      fallosSimulados++;
      return ruta.abort();
    }
    return ruta.continue();
  });

  await filaDe(pagina, LOTE_M1).getByRole('button', { name: /Eliminar el medicamento/ }).click();
  const dialogo = dialogoMotivo(pagina, 'Eliminar medicamento');
  await dialogo.waitFor({ timeout: 5000 });
  revisar('6b. Si falla la consulta del resumen se muestra un error y no se puede continuar',
    await aparece(pagina, 'No se pudo obtener el resumen de lotes')
    && await dialogo.getByRole('button', { name: 'Continuar' }).isDisabled());
  await pagina.screenshot({ path: `${CARPETA}/hu17-5a-error-resumen.png`, fullPage: true });

  await dialogo.getByRole('button', { name: 'Reintentar' }).click();
  await pagina.getByText('Se eliminarán el medicamento').first().waitFor({ timeout: 5000 });
  const texto = await dialogo.innerText();
  revisar('7. El aviso cuenta también el lote sin unidades: 3 lotes, 20 unidades y 1 lote caducado',
    texto.includes('3 lotes') && texto.includes('20 unidades') && texto.includes('1 lote caducado')
    && !(await dialogo.getByRole('button', { name: 'Continuar' }).isDisabled()));
  await pagina.screenshot({ path: `${CARPETA}/hu17-5-aviso-medicamento.png`, fullPage: true });

  await pagina.locator('#motivo-eliminacion').fill(MOTIVO);
  await pagina.locator('#nombre-eliminacion').fill(NOMBRE_MED);
  await dialogo.getByRole('button', { name: 'Continuar' }).click();
  const confirmar = dialogoConfirmar(pagina, '¿Eliminar el medicamento?');
  await confirmar.waitFor({ timeout: 5000 });
  await confirmar.getByRole('button', { name: 'Eliminar' }).click();

  revisar('8a. Se muestra "Medicamento eliminado"', await aparece(pagina, 'Medicamento eliminado'));
  await pagina.waitForTimeout(1500);
  revisar('8b. Todas sus filas desaparecen del inventario',
    (await filaDe(pagina, LOTE_M1).count()) === 0 && (await filaDe(pagina, LOTE_M2).count()) === 0);
  revisar('8c. Medicamento y lotes quedan inactivos sin borrarse',
    activoMed(idMed) === '0' && activoLote(LOTE_M1) === '0' && activoLote(LOTE_M2) === '0' && activoLote(LOTE_M3) === '0'
    && consultar(`SELECT COUNT(*) FROM medicamento WHERE id_medicamento = ${idMed}`) === '1');
  revisar('8d. Se registra una baja de 20 unidades con el motivo y un detalle por lote',
    bajasDe(idMed) === 2 && motivosDe(idMed) === MOTIVO
    && consultar(`SELECT SUM(cantidad_total) FROM movimiento m WHERE m.tipo = 'BAJA' AND m.id_movimiento IN (SELECT id_movimiento FROM detalle_movimiento WHERE id_medicamento = ${idMed})`) === '20');
  revisar('8e. La auditoría registra la eliminación',
    consultar(`SELECT COUNT(*) FROM auditoria WHERE accion = 'ELIMINAR MEDICAMENTO' AND id_registro = ${idMed}`) === '1');
  await pagina.screenshot({ path: `${CARPETA}/hu17-6-medicamento-eliminado.png`, fullPage: true });

  await abrirInventario(pagina, NOMBRE_VACIO);
  const filaVacia = pagina.getByRole('row').filter({ hasText: NOMBRE_VACIO });
  await filaVacia.waitFor({ timeout: 10000 });
  await filaVacia.getByRole('button', { name: /Eliminar el medicamento/ }).click();
  await dialogoMotivo(pagina, 'Eliminar medicamento').waitFor({ timeout: 5000 });
  await pagina.getByText('Se eliminarán el medicamento').first().waitFor({ timeout: 5000 });
  const textoVacio = await dialogoMotivo(pagina, 'Eliminar medicamento').innerText();
  revisar('9. Un medicamento sin unidades cuenta su lote vacío y también exige escribir el nombre',
    textoVacio.includes('1 lote') && textoVacio.includes('No hay unidades')
    && (await pagina.locator('#nombre-eliminacion').count()) === 1);
  await pagina.locator('#motivo-eliminacion').fill('Ya no se vende');
  await pagina.locator('#nombre-eliminacion').fill(NOMBRE_VACIO);
  await dialogoMotivo(pagina, 'Eliminar medicamento').getByRole('button', { name: 'Continuar' }).click();
  await dialogoConfirmar(pagina, '¿Eliminar el medicamento?').getByRole('button', { name: 'Eliminar' }).click();
  revisar('10. Sin unidades se elimina sin crear movimiento',
    await aparece(pagina, 'Medicamento eliminado') && activoMed(idVacio) === '0' && activoLote(LOTE_V) === '0'
    && bajasDe(idVacio) === 0);

  await pagina.goto(`${URL}/bitacora`);
  await pagina.locator('#filtro-medicamento').waitFor({ timeout: 10000 });
  await pagina.selectOption('#filtro-medicamento', { label: `${NOMBRE_MED} · Tabletas · 500 mg` });
  await pagina.selectOption('#filtro-tipo', 'BAJA');
  await pagina.getByRole('button', { name: 'Aplicar filtros' }).click();
  await pagina.waitForTimeout(1500);
  const cuerpo = await pagina.locator('body').innerText();
  revisar('11. La bitácora conserva la baja con su motivo después de eliminar',
    cuerpo.includes(NOMBRE_MED) && cuerpo.includes(MOTIVO));
  await pagina.screenshot({ path: `${CARPETA}/hu17-7-bitacora.png`, fullPage: true });

  await contexto.close();
}

await navegador.close();
console.log(fallas === 0 ? '\nTodas las pruebas pasaron.' : `\n${fallas} prueba(s) fallaron.`);
process.exit(fallas === 0 ? 0 : 1);
