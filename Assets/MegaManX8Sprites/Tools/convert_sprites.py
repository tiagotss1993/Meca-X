#!/usr/bin/env python3
"""
Prepara os sprites do Mega-Man-X8-16-bit (Godot) para o Unity.

O repositório já contém, ao lado de cada sprite, o export do Aseprite:
    nome.png   -> sprite sheet
    nome.json  -> posição de cada frame, duração (ms) e tags (= nomes das animações)
e o Godot guarda em nome.res o SpriteFrames gerado a partir disso, com o flag LOOP de cada animação.

Este script:
  1. encontra todos os pares .json/.png de Aseprite,
  2. valida que os frames cabem dentro do PNG,
  3. lê o flag de loop de cada animação do .res (Godot 3, comprimido com zstd),
  4. copia PNG + JSON (com "meta.godotAnimations" adicionado) para a pasta de saída, mantendo a estrutura,
  5. grava manifest.csv com o resumo.

Uso:
    pip install pillow zstandard
    python convert_sprites.py --repo ./Mega-Man-X8-16-bit --out ./UnityProject/Assets/X8Sprites
    python convert_sprites.py --repo ... --out ... --only src/Actors/Player      # só uma pasta
Depois, no Unity: menu  Tools > X8 > Aseprite JSON Importer.
"""
import argparse, csv, json, os, shutil, struct, sys

try:
    from PIL import Image
except ImportError:
    Image = None
try:
    import zstandard
except ImportError:
    zstandard = None


# ---------------------------------------------------------------- leitura do .res (Godot 3)
def load_res(path):
    d = open(path, 'rb').read()
    if d[:4] != b'RSCC':
        return d
    if zstandard is None:
        raise RuntimeError('instale zstandard (pip install zstandard) para ler loops do .res')
    mode, block, total = struct.unpack('<III', d[4:16])
    if mode != 2:
        raise RuntimeError('compressão do .res não suportada (modo %d)' % mode)
    n = (total + block - 1) // block
    sizes = struct.unpack('<%dI' % n, d[16:16 + 4 * n])
    off, out = 16 + 4 * n, b''
    dec = zstandard.ZstdDecompressor()
    for s in sizes:
        out += dec.decompress(d[off:off + s], max_output_size=1 << 22)
        off += s
    return out


def _sv(s):
    b = s.encode() + b'\0'
    return struct.pack('<II', 5, len(b)) + b


def read_godot_animations(res_path):
    """Retorna [{name, fps, loop}] de um SpriteFrames .res (Godot 3 binário)."""
    d = load_res(res_path)
    key, out, pos = _sv('name'), [], 0
    k_speed, k_loop = _sv('speed'), _sv('loop')
    while True:
        i = d.find(key, pos)
        if i < 0:
            break
        p = i + len(key)
        t, l = struct.unpack('<II', d[p:p + 8])
        if t != 5:
            pos = i + 1
            continue
        name = d[p + 8:p + 8 + l - 1].decode('utf-8', 'replace')
        p += 8 + l
        if d[p:p + len(k_speed)] != k_speed:
            pos = i + 1
            continue
        p += len(k_speed)
        fps, = struct.unpack('<f', d[p + 4:p + 8])
        p += 8
        if d[p:p + len(k_loop)] != k_loop:
            pos = i + 1
            continue
        p += len(k_loop)
        _, v = struct.unpack('<II', d[p:p + 8])
        p += 8
        out.append({'name': name, 'fps': round(fps, 3), 'loop': bool(v)})
        pos = p
    return out


# grade (hframes x vframes): dash 3x2, smoke 3x3, charge_1/2 4x4, lemon_hit/charge_hit 2x2
EFFECT_TEXTURES = ['dash', 'smoke', 'charge_1', 'charge_2', 'lemon_hit', 'charge_hit', 'old_lemon_hit', 'small_smoke', 'explosion', 'remains']


PLAYER_SOUNDS = ['JUMP', 'DASH', 'SLIDE', 'DAMAGE', 'LAND', 'CHARGE_MAX', 'MMX - Charge', 'MEDIUM_SHOT',
                 'CHARGED_SHOT', '01 - MMX - X Regular Shot', '11 - MMX - X Die', 'HIT', '56 - MMX - Enemy Death']


# ---------------------------------------------------------------- principal
def is_aseprite_json(j):
    return (isinstance(j, dict) and 'frames' in j and 'meta' in j
            and 'aseprite' in str(j['meta'].get('app', '')).lower())


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--repo', required=True)
    ap.add_argument('--out', required=True)
    ap.add_argument('--only', default='', help='subpasta (relativa ao repo) para converter')
    ap.add_argument('--effects', action='store_true', help='copia também as texturas de efeitos (dash, fumaça, carga, impacto)')
    ap.add_argument('--audio', action='store_true', help='copia os sons do jogador (pasta Audio)')
    args = ap.parse_args()

    root = os.path.abspath(os.path.join(args.repo, args.only))
    repo = os.path.abspath(args.repo)
    rows, skipped = [], []

    for dp, dn, fn in os.walk(root):
        dn[:] = [x for x in dn if x not in ('.git', 'addons')]
        for f in fn:
            if not f.lower().endswith('.json'):
                continue
            jp = os.path.join(dp, f)
            try:
                j = json.load(open(jp, encoding='utf-8'))
            except Exception:
                continue
            if not is_aseprite_json(j):
                continue
            rel = os.path.relpath(dp, repo)
            png = os.path.join(dp, j['meta']['image'])
            if not os.path.exists(png):
                skipped.append((os.path.join(rel, f), 'PNG ausente: ' + j['meta']['image']))
                continue
            frames = j['frames'] if isinstance(j['frames'], list) else list(j['frames'].values())
            if Image:
                W, H = Image.open(png).size
                bad = [i for i, fr in enumerate(frames)
                       if fr['frame']['x'] + fr['frame']['w'] > W or fr['frame']['y'] + fr['frame']['h'] > H]
                if bad:
                    skipped.append((os.path.join(rel, f), 'frames fora do PNG: %s' % bad[:5]))
                    continue
            if isinstance(j['frames'], dict):           # normaliza para lista
                j['frames'] = frames

            # loops vindos do .res
            stem = os.path.splitext(f)[0]
            res = next((os.path.join(dp, stem + e) for e in ('.res',) if os.path.exists(os.path.join(dp, stem + e))), None)
            loops = []
            if res:
                try:
                    loops = read_godot_animations(res)
                except Exception as e:
                    print('aviso: %s: %s' % (res, e), file=sys.stderr)
            j['meta']['godotAnimations'] = loops

            odir = os.path.join(args.out, rel)
            os.makedirs(odir, exist_ok=True)
            shutil.copy2(png, os.path.join(odir, os.path.basename(png)))
            with open(os.path.join(odir, f), 'w', encoding='utf-8') as fh:
                json.dump(j, fh)
            tags = j['meta'].get('frameTags', [])
            rows.append([os.path.join(rel, f), len(frames), len(tags), len(loops),
                         sum(1 for a in loops if a['loop']), 'sim' if res else 'não'])

    if args.effects:
        edir = os.path.join(args.out, 'Effects')
        os.makedirs(edir, exist_ok=True)
        for n in EFFECT_TEXTURES:
            src = os.path.join(repo, 'src', 'Effects', 'Textures', n + '.png')
            if os.path.exists(src):
                shutil.copy2(src, os.path.join(edir, n + '.png'))
            else:
                print('  efeito ausente:', n)

    if args.audio:
        adir = os.path.join(args.out, 'Audio')
        os.makedirs(adir, exist_ok=True)
        for n in PLAYER_SOUNDS:
            src = os.path.join(repo, 'src', 'Sounds', n + '.wav')
            if os.path.exists(src):
                shutil.copy2(src, os.path.join(adir, n.replace(' - ', '_').replace(' ', '_') + '.wav'))
            else:
                print('  som ausente:', n)

    os.makedirs(args.out, exist_ok=True)
    with open(os.path.join(args.out, 'manifest.csv'), 'w', newline='', encoding='utf-8') as fh:
        w = csv.writer(fh)
        w.writerow(['json', 'frames', 'tags', 'anims_com_loop_info', 'anims_loop', 'tem_res'])
        w.writerows(rows)
    print('convertidos: %d   ignorados: %d' % (len(rows), len(skipped)))
    for s in skipped:
        print('  ignorado:', s[0], '-', s[1])
    print('manifest:', os.path.join(args.out, 'manifest.csv'))


if __name__ == '__main__':
    main()
