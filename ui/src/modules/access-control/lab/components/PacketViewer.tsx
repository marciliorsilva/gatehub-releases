// =============================================================================
// PacketViewer — exibe payload em formato hex dump clássico
//
// Layout por linha (16 bytes):
//   Offset  |  00 01 02 03 04 05 06 07  08 09 0A 0B 0C 0D 0E 0F  |  ASCII
// =============================================================================

interface PacketViewerProps {
  hex:  string;   // "55 AA 03 06 02 00 00 00 00 00"
  text: string;   // representação ASCII segura
  size: number;
}

export function PacketViewer({ hex, text, size }: PacketViewerProps) {
  if (!hex || size === 0) {
    return (
      <div style={{ color: '#6b7280', fontStyle: 'italic', fontSize: 12 }}>
        (sem payload)
      </div>
    );
  }

  const bytes = hex.split(' ').filter(Boolean);
  const rows: string[][] = [];
  for (let i = 0; i < bytes.length; i += 16) {
    rows.push(bytes.slice(i, i + 16));
  }

  return (
    <div style={{
      fontFamily: 'monospace',
      fontSize: 12,
      backgroundColor: '#0f172a',
      color: '#e2e8f0',
      borderRadius: 6,
      padding: '10px 14px',
      overflowX: 'auto',
      lineHeight: '1.8',
    }}>
      {/* Header */}
      <div style={{ color: '#64748b', marginBottom: 4, userSelect: 'none' }}>
        {'Offset   00 01 02 03 04 05 06 07  08 09 0A 0B 0C 0D 0E 0F   ASCII'}
      </div>
      <div style={{ borderTop: '1px solid #1e293b', marginBottom: 4 }} />

      {rows.map((row, rowIdx) => {
        const offset = (rowIdx * 16).toString(16).toUpperCase().padStart(6, '0');
        const left  = row.slice(0, 8);
        const right = row.slice(8, 16);

        const hexLeft  = left.join(' ').padEnd(23, ' ');
        const hexRight = right.join(' ').padEnd(23, ' ');

        // ASCII desta linha
        const asciiStart = rowIdx * 16;
        const asciiEnd   = Math.min(asciiStart + 16, text.length);
        const asciiStr   = text.slice(asciiStart, asciiEnd).padEnd(16, ' ');

        return (
          <div key={rowIdx} style={{ display: 'flex', gap: 8, whiteSpace: 'pre' }}>
            <span style={{ color: '#64748b' }}>{offset}</span>
            <span style={{ color: '#93c5fd' }}>{hexLeft}</span>
            <span style={{ color: '#7dd3fc' }}> {hexRight}</span>
            <span style={{ color: '#4ade80', paddingLeft: 4 }}>  {asciiStr}</span>
          </div>
        );
      })}

      <div style={{ borderTop: '1px solid #1e293b', marginTop: 4, paddingTop: 4, color: '#64748b' }}>
        {size} byte{size !== 1 ? 's' : ''}
      </div>
    </div>
  );
}
