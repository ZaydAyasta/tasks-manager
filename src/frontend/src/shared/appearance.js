export const patterns = [
  { id: 'fluid', label: 'Fluido' },
  { id: 'seigaiha', label: 'Seigaiha' },
  { id: 'asanoha', label: 'Asanoha' },
  { id: 'kikko', label: 'Kikkō' },
  { id: 'kumo', label: 'Kumo' },
  { id: 'musubi', label: 'Musubi' },
  { id: 'origami', label: 'Origami' },
  { id: 'take', label: 'Take' },
  { id: 'plain', label: 'Liso' }
]

export const palettes = [
  { id: 'nakama', label: 'Nakama', canvas: '#f2f4fa', motif: '#526da9', accent: '#a77d12' },
  { id: 'ocean', label: 'Océano', canvas: '#edf5fb', motif: '#337aa9', accent: '#177c83' },
  { id: 'jade', label: 'Jade', canvas: '#eef7f2', motif: '#3c806e', accent: '#4d771c' },
  { id: 'lilac', label: 'Lavanda', canvas: '#f4f0fa', motif: '#755ba6', accent: '#a15589' },
  { id: 'clay', label: 'Arcilla', canvas: '#fbf1ed', motif: '#ac6758', accent: '#9a5032' },
  { id: 'sand', label: 'Arena', canvas: '#fbf6ea', motif: '#997938', accent: '#a66a25' }
]

export const defaultAppearance = Object.freeze({ pattern: 'fluid', palette: 'nakama' })

export function appearanceColors(id) {
  const { canvas, motif, accent } = palettes.find(palette => palette.id === id) ?? palettes[0]
  return { '--appearance-canvas': canvas, '--appearance-motif': motif, '--appearance-accent': accent }
}
