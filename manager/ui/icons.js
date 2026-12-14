'use strict';
const symbols = {
  overview: 'M3 3h7v8H3zM14 3h7v5h-7zM3 15h7v6H3zM14 12h7v9h-7z',
  library: 'M12 3 2 8l10 5 10-5ZM2 12l10 5 10-5M2 16l10 5 10-5',
  profiles: 'M3 5h7l2 2h9v13H3zM3 10h18',
  backups: 'M3 5v6h6M3 11a9 9 0 1 1 2 7M12 7v6l4 2',
  diagnostics: 'M2 12h5l3-9 4 18 3-9h5',
  guide: 'M12 6Q8 3 2 4v15q6-1 10 2 4-3 10-2V4q-6-1-10 2v15',
  external: 'M14 4h6v6M20 4 10 14M9 5H4v15h15v-5',
  power: 'M12 2v10M6 5a9 9 0 1 0 12 0',
  check: 'm5 12 4.5 4.4L19 7',
  checkcircle: 'M22 12a10 10 0 1 1-20 0 10 10 0 0 1 20 0M7.5 12l3 3 6-6',
  box: 'm3 7 9-5 9 5v10l-9 5-9-5zM3 7l9 5 9-5M12 12v10M7.5 4.5l9 5',
  orbit: 'M19 12a7 7 0 1 1-14 0 7 7 0 0 1 14 0M7 9C-4 17 2 21 14 15S24 3 16 6',
  folder: 'M3 19V5h7l2 2h8v4M3 19h16l3-8H6Z',
  down: 'M6 9l6 6 6-6',
  left: 'M14 6l-6 6 6 6',
  right: 'm10 6 6 6-6 6',
  close: 'M6 6l12 12M18 6 6 18',
  plus: 'M5 12h14M12 5v14',
  refresh: 'M21 4v6h-6M3 20v-6h6M4 9a8.5 8.5 0 0 1 16-1l1 2M3 14l1 2a8.5 8.5 0 0 0 16-1',
  download: 'M12 3v12m-5-5 5 5 5-5M4 15v5h16v-5',
  play: 'M6 4 20 12 6 20Z',
  cloud: 'M7 18h11a4 4 0 0 0 .3-8A6.5 6.5 0 0 0 5.5 9 4.6 4.6 0 0 0 7 18Z',
  file: 'M5 3h9l5 5v13H5ZM14 3v6h5M9 13h6M9 17h4',
  chip: 'M5 5h14v14H5zM9 9h6v6H9zM9 2v3M15 2v3M9 19v3M15 19v3M2 9h3M2 15h3M19 9h3M19 15h3',
  waves: 'M2 9q3-5 6 0t6 0 7 0M2 15q3-5 6 0t6 0 7 0',
  image: 'M3 4h18v16H3zM3 17l6-7 5 6 3-3 4 4M16 8h1',
  route: 'M5 18h12a3 3 0 1 0 0-6H8a3 3 0 1 1 0-6h10M4 16a2 2 0 1 0 0 4 2 2 0 0 0 0-4M18 3l3 3-3 3',
  warn: 'M12 3 1.8 21h20.4ZM12 9v5M12 17v.3',
  info: 'M22 12a10 10 0 1 1-20 0 10 10 0 0 1 20 0M12 11v5M12 7v.2',
  edit: 'M4 16 16 4l4 4L8 20H4ZM13 7l4 4',
  search: 'M17 10a7 7 0 1 1-14 0 7 7 0 0 1 14 0M15 15l6 6',
  users: 'M14 8a4 4 0 1 1-8 0 4 4 0 0 1 8 0M3 20a7 7 0 0 1 14 0M18 6q4 3 0 6M19 15q3 1 3 5',
  shield: 'M12 2 3 6v5q0 7 9 11 9-4 9-11V6ZM8 12l3 3 5-6',
  settings:
    'M3 7h5m4 0h9M3 17h9m4 0h5M12 7a2 2 0 1 0-4 0 2 2 0 0 0 4 0M16 17a2 2 0 1 0-4 0 2 2 0 0 0 4 0',
};
function icon(name, n = 18) {
  return (
    '<svg aria-hidden="true" width="' +
    n +
    '" height="' +
    n +
    '" fill="' +
    (name === 'play' ? 'currentColor' : 'none') +
    '" viewBox="0 0 24 24" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round" stroke-width="1.75"><path d="' +
    symbols[name] +
    '"></path></svg>'
  );
}
