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
const VICTIMA = `e2e.elimina.${SUFIJO}`;
const CONSERVADA = `e2e.conserva.${SUFIJO}`;

let fallas = 0;
function revisar(descripcion, condicion) {
  console.log(`${condicion ? 'OK   ' : 'FALLA'}  ${descripcion}`);
  if (!condicion) fallas++;
}

function consultar(sql) {
  return execSync(`${MYSQL} -e "${sql}"`).toString().trim();
}

async function api(cookie, metodo, ruta, cuerpo) {
  const respuesta = await fetch(`${API}${ruta}`, {
    method: metodo,
    headers: { 'Content-Type': 'application/json', ...(cookie ? { Cookie: cookie } : {}) },
    body: cuerpo ? JSON.stringify(cuerpo) : undefined,
  });
  const texto = await respuesta.text();
  return { estado: respuesta.status, json: texto ? JSON.parse(texto) : null, respuesta };
}

async function sesionApi(nombreUsuario, contrasenia) {
  const { respuesta } = await api(null, 'POST', '/api/sesiones/iniciar', { nombreUsuario, contrasenia });
  return respuesta.headers.getSetCookie()[0].split(';')[0];
}

async function crearCuenta(cookieAdmin, nombreUsuario) {
  const { estado, json } = await api(cookieAdmin, 'POST', '/api/usuarios', {
    nombre: 'Prueba', apellidos: 'Elimina E2E', nombreUsuario, correo: `${nombreUsuario}@etbotfarma.test`,
    telefono: '5500000018', contrasenia: CONTRASENIA, idRol: 2,
  });
  if (estado !== 201) throw new Error(`No se pudo crear ${nombreUsuario}: ${estado}`);
  return json.idUsuario;
}

async function iniciarSesion(pagina, nombreUsuario, contrasenia) {
  await pagina.goto(`${URL}/iniciar-sesion`);
  await pagina.fill('#nombreUsuario', nombreUsuario);
  await pagina.fill('#contrasenia', contrasenia);
  await pagina.click('button[type=submit]');
}

async function aparece(pagina, texto, tiempo = 5000) {
  try {
    await pagina.getByText(texto).first().waitFor({ timeout: tiempo });
    return true;
  } catch {
    return false;
  }
}

async function buscar(pagina, texto) {
  await pagina.fill('#busqueda', texto);
  await pagina.waitForTimeout(1200);
}

const cookieAdmin = await sesionApi('admin', CONTRASENIA_ADMIN);
const idVictima = await crearCuenta(cookieAdmin, VICTIMA);
const idConservada = await crearCuenta(cookieAdmin, CONSERVADA);
const cookieVictima = await sesionApi(VICTIMA, CONTRASENIA);
const antes = consultar('SELECT COUNT(*) FROM usuario');

const navegador = await chromium.launch();

{
  const contexto = await navegador.newContext({ viewport: { width: 1280, height: 900 } });
  const pagina = await contexto.newPage();
  await iniciarSesion(pagina, 'admin', CONTRASENIA_ADMIN);
  await pagina.waitForURL('**/inicio', { timeout: 15000 });
  await pagina.goto(`${URL}/usuarios`);
  await buscar(pagina, VICTIMA);

  const fila = pagina.locator('tr', { hasText: VICTIMA });
  revisar('1. La lista de usuarios muestra el botón "Eliminar" en cada fila',
    await fila.getByRole('button', { name: /eliminar/i }).isVisible());

  await fila.getByRole('button', { name: /eliminar/i }).click();
  revisar('2a. Aparece un aviso de confirmación con el nombre', await aparece(pagina, 'Eliminar usuario'));
  const dialogo = await pagina.locator('dialog[open]').innerText();
  revisar('2b. El aviso nombra al usuario y dice que se conserva la bitácora',
    dialogo.includes(VICTIMA) && dialogo.includes('bitácora'));
  await pagina.screenshot({ path: `${CARPETA}/hu18-1-confirmacion.png`, fullPage: true });

  await pagina.getByRole('button', { name: 'Cancelar' }).click();
  await pagina.waitForTimeout(500);
  revisar('3. Cancelar no elimina nada', consultar(`SELECT activo FROM usuario WHERE id_usuario = ${idVictima}`) === '1'
    && (await pagina.locator('tr', { hasText: VICTIMA }).count()) === 1);

  await fila.getByRole('button', { name: /eliminar/i }).click();
  await pagina.locator('dialog[open]').waitFor();
  await pagina.locator('dialog[open]').getByRole('button', { name: 'Eliminar' }).dblclick();
  revisar('4a. Al confirmar se muestra "Usuario eliminado"', await aparece(pagina, 'Usuario eliminado'));
  await pagina.waitForTimeout(1500);
  revisar('4b. La fila desaparece de la lista', (await pagina.locator('tr', { hasText: VICTIMA }).count()) === 0);
  await pagina.screenshot({ path: `${CARPETA}/hu18-2-eliminado.png`, fullPage: true });

  revisar('5. El usuario no se borra de la base de datos: queda inactivo',
    consultar(`SELECT activo FROM usuario WHERE id_usuario = ${idVictima}`) === '0');
  revisar('6. Los clics repetidos eliminan una sola vez (una sola auditoría)',
    consultar(`SELECT COUNT(*) FROM auditoria WHERE accion = 'ELIMINAR USUARIO' AND id_registro = ${idVictima}`) === '1');

  const usuariosDespues = await api(cookieVictima, 'GET', '/api/usuarios');
  revisar('7. La sesión abierta del usuario eliminado se cerró (401)', usuariosDespues.estado === 401);

  await buscar(pagina, CONSERVADA);
  revisar('8. Los demás usuarios siguen en la lista',
    (await pagina.locator('tr', { hasText: CONSERVADA }).count()) === 1
    && consultar(`SELECT activo FROM usuario WHERE id_usuario = ${idConservada}`) === '1');

  await buscar(pagina, 'admin');
  const filaAdmin = pagina.locator('tr', { has: pagina.getByRole('cell', { name: 'admin', exact: true }) });
  await filaAdmin.getByRole('button', { name: /eliminar/i }).click();
  await pagina.locator('dialog[open]').waitFor();
  await pagina.locator('dialog[open]').getByRole('button', { name: 'Eliminar' }).click();
  revisar('9a. No se puede eliminar el propio usuario: se muestra el motivo',
    await aparece(pagina, 'No puedes eliminar tu propio usuario.'));
  revisar('9b. El administrador sigue activo', consultar(`SELECT activo FROM usuario WHERE nombre_usuario = 'admin'`) === '1');
  await pagina.screenshot({ path: `${CARPETA}/hu18-3-propio-usuario.png`, fullPage: true });

  await contexto.close();
}

{
  const contexto = await navegador.newContext({ viewport: { width: 1280, height: 900 } });
  const pagina = await contexto.newPage();
  await iniciarSesion(pagina, VICTIMA, CONTRASENIA);
  await pagina.waitForTimeout(2500);
  revisar('10. El usuario eliminado no puede iniciar sesión', pagina.url().includes('iniciar-sesion'));
  await contexto.close();
}

{
  const cookieConservada = await sesionApi(CONSERVADA, CONTRASENIA);
  const comoEmpleado = await api(cookieConservada, 'DELETE', `/api/usuarios/${idConservada}`);
  revisar('11. Un Empleado no puede eliminar usuarios (403)', comoEmpleado.estado === 403);
  const sinSesion = await api(null, 'DELETE', `/api/usuarios/${idConservada}`);
  revisar('12. Sin sesión el servidor responde 401', sinSesion.estado === 401);
  const inexistente = await api(cookieAdmin, 'DELETE', '/api/usuarios/987654');
  revisar('13. Un usuario inexistente responde 404', inexistente.estado === 404);
}

await navegador.close();

revisar('14. Eliminar no borra filas: el total de usuarios no cambió', consultar('SELECT COUNT(*) FROM usuario') === antes);

console.log(fallas === 0 ? '\nTodas las comprobaciones de HU-18 pasaron.' : `\n${fallas} comprobación(es) de HU-18 fallaron.`);
process.exit(fallas === 0 ? 0 : 1);
