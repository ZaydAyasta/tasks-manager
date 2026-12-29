export const patterns = [
  { id: 'fluid', label: 'Fluido' },
  { id: 'seigaiha', label: 'Seigaiha' },
  { id: 'asanoha', label: 'Asanoha' },
  { id: 'kikko', label: 'Kikkō' },
  { id: 'relief', label: 'Relieve' },
  { id: 'musubi', label: 'Musubi' },
  { id: 'prism', label: 'Prisma' },
  { id: 'take', label: 'Take' },
  { id: 'plain', label: 'Liso' },
  { id: 'cut-paper', label: 'Recortes', detail: 'Papel superpuesto', extra: true },
  { id: 'herbarium', label: 'Herbario', detail: 'Siluetas de helechos', extra: true },
  { id: 'terrazzo', label: 'Terrazo', detail: 'Fragmentos de piedra', extra: true },
  { id: 'stitches', label: 'Puntadas', detail: 'Bordado sobre tela', extra: true },
  { id: 'stained-glass', label: 'Vitral', detail: 'Vidrio de color', extra: true },
  { id: 'mist', label: 'Bruma', detail: 'Manchas suaves de color', extra: true }
]

// Each row lists canvas, card, sidebar, link, highlight, and decorative ink.
export const palettes = [
  { id: 'nakama', label: 'Nakama',
    light: ['#f2f4fa', '#ffffff', '#050452', '#08075a', '#ffc800', '#526da9'],
    dark: ['#14172b', '#1e233c', '#090b28', '#c3c9ff', '#ffcf49', '#828ee1'] },
  { id: 'ocean', label: 'Océano',
    light: ['#eaf3fa', '#fcfeff', '#102e4a', '#185784', '#65d4ef', '#337aa9'],
    dark: ['#101e2d', '#182d41', '#0a1828', '#91d5ff', '#55d4ea', '#5aace3'] },
  { id: 'jade', label: 'Jade',
    light: ['#eaf4ee', '#fcfffc', '#153c31', '#236653', '#a3df89', '#3c806e'],
    dark: ['#12231e', '#1b3128', '#0a1b15', '#9be4bc', '#b4dc71', '#6caf8b'] },
  { id: 'lilac', label: 'Lavanda',
    light: ['#f1ecf8', '#fffdff', '#372351', '#593b83', '#d4a7f4', '#755ba6'],
    dark: ['#211a31', '#30253f', '#181021', '#dbc1ff', '#e6a9e6', '#a487de'] },
  { id: 'clay', label: 'Arcilla',
    light: ['#f8eee9', '#fffcfa', '#502c28', '#883d30', '#f1a98c', '#ac6758'],
    dark: ['#291b1a', '#3c2826', '#1c1010', '#ffb4a0', '#efab7b', '#d18776'] },
  { id: 'sand', label: 'Arena',
    light: ['#f8f2e4', '#fffdf7', '#473528', '#76501e', '#f3ca78', '#997938'],
    dark: ['#252016', '#352d21', '#18150f', '#f6d99e', '#edbe68', '#c2a16b'] },
  { id: 'kuro', label: 'Kuro Oro', detail: 'Negro lacado, oro y marfil', extra: true,
    light: ['#eadbbc', '#fff8e8', '#151210', '#653c12', '#c4872e', '#95642a'],
    dark: ['#100e0b', '#252017', '#080808', '#ffda8f', '#e4ad41', '#b48b41'],
    surfaces: {
      light: { header: '#271d13', headerInk: '#ffdfa0', control: '#edb84e', controlInk: '#251604',
        selected: '#f6d78a', selectedInk: '#251604', navInk: '#ffe9b9', outline: '#c1a16a' },
      dark: { header: '#291e10', headerInk: '#ffdc86', control: '#f0bb53', controlInk: '#211605',
        selected: '#443315', selectedInk: '#ffe09b', navInk: '#f8dfae', outline: '#715426' }
    } },
  { id: 'arcade', label: 'Arcade UV', detail: 'Violeta, magenta y menta', extra: true,
    light: ['#ecddfc', '#fff6fc', '#381284', '#6f176c', '#00c9b4', '#9d47c4'],
    dark: ['#170c29', '#2d1840', '#210740', '#ff9ed9', '#72ffe3', '#ab61ef'],
    surfaces: {
      light: { header: '#5b1bb3', headerInk: '#fff3fe', control: '#ad006c', controlInk: '#fff',
        selected: '#76f4df', selectedInk: '#1d1740', navInk: '#faf1ff', outline: '#c497e5' },
      dark: { header: '#411667', headerInk: '#f7ddff', control: '#ff75ce', controlInk: '#2e072b',
        selected: '#71ffdf', selectedInk: '#0b2928', navInk: '#f5dfff', outline: '#9157ad' }
    } },
  { id: 'phosphor', label: 'Fósforo', detail: 'Lima eléctrico y grafito', extra: true,
    light: ['#e5edcb', '#f9fbe9', '#d3f44e', '#355415', '#759d16', '#6b8426'],
    dark: ['#131b12', '#202b1c', '#0d140a', '#d3f87c', '#c5f242', '#91b848'],
    surfaces: {
      light: { header: '#22301e', headerInk: '#e3ff91', control: '#c5ec3c', controlInk: '#223017',
        selected: '#23331d', selectedInk: '#f0ffb0', navInk: '#263211', outline: '#91a759', heading: '#283719' },
      dark: { header: '#303d20', headerInk: '#e4ff9e', control: '#c9f04c', controlInk: '#213014',
        selected: '#c9f04c', selectedInk: '#233017', navInk: '#e3f1c5', outline: '#627e39' }
    } },
  { id: 'mandarin', label: 'Mandarina Pop', detail: 'Naranja intenso y azul cobalto', extra: true,
    light: ['#ffe0c2', '#fff6e8', '#ff8b52', '#193e93', '#b83d12', '#d65936'],
    dark: ['#291a19', '#3b2624', '#642810', '#aec9ff', '#ffa56d', '#db7950'],
    surfaces: {
      light: { header: '#1d46a4', headerInk: '#fff4e8', control: '#204cb0', controlInk: '#fff',
        selected: '#173982', selectedInk: '#fff4e0', navInk: '#321509', outline: '#dc9673', heading: '#452216' },
      dark: { header: '#243b76', headerInk: '#e5eeff', control: '#abc8ff', controlInk: '#14234a',
        selected: '#ffa16b', selectedInk: '#362016', navInk: '#ffedda', outline: '#b26746' }
    } }
]

export const defaultAppearance = Object.freeze({ pattern: 'fluid', palette: 'nakama', mode: 'light' })

export function appearanceColors(id, mode) {
  const palette = palettes.find(option => option.id === id) ?? palettes[0]
  const scheme = mode === 'dark' ? 'dark' : 'light'
  const [canvas, paper, sidebar, link, accent, motif] = palette[scheme]
  const surfaces = palette.surfaces?.[scheme]
  return {
    '--canvas': canvas,
    '--paper': paper,
    '--sidebar-surface': sidebar,
    '--blue': link,
    '--yellow': accent,
    '--appearance-motif': motif,
    '--appearance-accent': accent,
    // Reset optional roles where a preview nests a standard palette inside an extra theme.
    '--theme-header': surfaces?.header ?? 'initial',
    '--theme-header-ink': surfaces?.headerInk ?? 'initial',
    '--theme-control': surfaces?.control ?? 'initial',
    '--theme-control-ink': surfaces?.controlInk ?? 'initial',
    '--theme-selected': surfaces?.selected ?? 'initial',
    '--theme-selected-ink': surfaces?.selectedInk ?? 'initial',
    '--theme-nav-ink': surfaces?.navInk ?? 'initial',
    '--theme-outline': surfaces?.outline ?? 'initial',
    '--theme-heading': surfaces?.heading ?? 'initial'
  }
}
