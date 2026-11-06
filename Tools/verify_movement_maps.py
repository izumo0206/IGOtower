"""Validate map23-26 holes, CSV data and A/C/I/J solutions (not Unity runtime).

Coordinates use columns a-e and rows 1-5 from the top. This mirrors the current
OnPlaced -> enemy movement/RegisterUnit -> ally RegisterUnit -> retaliation order.
"""
import argparse
import csv
import json
import time

from verify_value_maps import ROOT, RES, field

DIRS = {'up': (0, -1), 'right': (1, 0), 'down': (0, 1), 'left': (-1, 0)}


def offset(p, direction, distance=1):
    dx, dy = DIRS[direction]
    x, y = p % 5 + dx * distance, p // 5 + dy * distance
    return y * 5 + x if 0 <= x < 5 and 0 <= y < 5 else -1


def load(n):
    lines = (RES / f'Stage/map{n}.txt').read_text(encoding='utf-8-sig').splitlines()
    hp, cost, roster = lines[0].split()
    grid = [list(map(int, line.split())) for line in lines[1:]][::-1]
    assert len(grid) == 5 and all(len(row) == 5 for row in grid)
    assert all(value >= 0 for row in grid for value in row)
    valid, enemies, units = set(), [], {}
    for y, row in enumerate(grid):
        for x, value in enumerate(row):
            if value == 0:
                continue
            valid.add(y * 5 + x)
            if value > 1:
                data = (RES / f'EnemyUnit/{value}.asset').read_text(encoding='utf-8-sig')
                enemies.append((y * 5 + x, int(field(data, 'attackPower')), int(field(data, 'maxHp'))))
    for uid in roster.removeprefix('allies=').split(','):
        data = (RES / f'AllyUnit/{uid}.asset').read_text(encoding='utf-8-sig')
        assert int(field(data, 'skillTiming')) == 1
        units[field(data, 'unitName')] = tuple(int(field(data, k)) for k in ('cost', 'attackPower', 'skillType'))
    return int(hp), int(cost), valid, tuple(sorted(enemies)), units


class BoardSearch:
    def __init__(self, valid, units):
        self.valid, self.units = valid, units
        self.neighbors = {p: tuple(q for d in DIRS if (q := offset(p, d)) in valid) for p in valid}

    def can_place(self, p, enemies, occupied):
        live = {e[0] for e in enemies}
        return (p in self.valid and p not in live and not occupied & (1 << p)
                and any(q not in live for q in self.neighbors[p]))

    def capture_neighbors(self, center, enemies, occupied):
        # RuleSystem checks neighbors of the registered unit, not that unit itself.
        return [e for e in enemies if e[0] not in self.neighbors[center]
                or not all(occupied & (1 << q) for q in self.neighbors[e[0]])]

    def advance(self, state, p, name, direction):
        enemies, health, occupied, remaining = state
        price, power, skill = self.units[name]
        if price > remaining or not self.can_place(p, enemies, occupied):
            return None
        after = list(enemies)
        if skill == 4:
            health += power
        elif skill == 1:
            target = offset(p, direction)
            after = [(q, a, h-power) if q == target else (q, a, h) for q, a, h in after]
            after = [e for e in after if e[2] > 0]
        elif skill in (7, 8):
            target = offset(p, direction, 1 if skill == 7 else 2)
            index = next((i for i, e in enumerate(after) if e[0] == target), None)
            if index is not None:
                dest = offset(target, direction, power if skill == 7 else -power)
                # The new ally is still a preview and has not been registered.
                # The origin enemy still exists while CanPlaceAlly checks dest.
                if self.can_place(dest, after, occupied):
                    _, attack, hp = after[index]
                    after[index] = (dest, attack, hp)
                    after = self.capture_neighbors(dest, after, occupied)
        else:
            raise AssertionError(f'Unsupported skill: {skill}')
        placed = occupied | (1 << p)
        after = self.capture_neighbors(p, after, placed)
        health -= sum(e[1] for e in after)
        if health <= 0:
            return None
        return tuple(sorted(after)), health, placed, remaining-price

    def solve(self, hp, cost, enemies, seconds=30):
        started, nodes, seen = time.monotonic(), 0, {}

        def visit(state):
            nonlocal nodes
            nodes += 1
            if nodes % 128 == 0 and time.monotonic() - started > seconds:
                raise TimeoutError
            current, health, occupied, remaining = state
            if not current:
                return []
            if remaining <= 0:
                return None
            key = (current, occupied, remaining)
            if seen.get(key, -1) >= health:
                return None
            seen[key] = health
            actions, outcomes = [], set()
            for p in sorted(self.valid):
                if not self.can_place(p, current, occupied):
                    continue
                for name, (price, power, skill) in self.units.items():
                    if price > remaining:
                        continue
                    for direction in (('none',) if skill == 4 else DIRS):
                        nxt = self.advance(state, p, name, direction)
                        if nxt is None or nxt in outcomes:
                            continue
                        outcomes.add(nxt)
                        killed = sum(e[1] for e in current) - sum(e[1] for e in nxt[0])
                        progress = sum(e[2] for e in current) - sum(e[2] for e in nxt[0])
                        score = killed * 100 + progress * 8 + nxt[1]
                        # Prefer moves that leave high-HP enemies near capture.
                        score += sum(5 for q, _, _ in nxt[0] for r in self.neighbors[q] if nxt[2] & (1 << r))
                        step = (chr(97 + p % 5) + str(p // 5 + 1), name, direction, nxt[1])
                        actions.append((score, nxt, step))
            actions.sort(key=lambda action: action[0], reverse=True)
            for _, nxt, step in actions:
                rest = visit(nxt)
                if rest is not None:
                    return [step] + rest
            # With only entry effects, a pass cannot improve the state.
            return None

        try:
            steps = visit((enemies, hp, 0, cost))
            return dict(status='SOLVED' if steps is not None else 'NO_SOLUTION', nodes=nodes, steps=steps)
        except TimeoutError:
            return dict(status='UNKNOWN', nodes=nodes, steps=None)


def main():
    for uid, name, cost, skill in [('009', 'I', 1, 7), ('010', 'J', 2, 8)]:
        data = (RES / f'AllyUnit/{uid}.asset').read_text(encoding='utf-8-sig')
        assert field(data, 'unitName') == name
        assert tuple(int(field(data, k)) for k in ('cost', 'maxHp', 'attackPower', 'skillTiming', 'skillType')) == (cost, 2, 1, 1, skill)
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--csv', type=str)
    parser.add_argument('--seconds', type=float, default=30)
    parser.add_argument('--exclude', nargs='+', default=[])
    args = parser.parse_args()
    entries = json.loads((ROOT / 'Docs/穴と強制移動マップ_データ.json').read_text(encoding='utf-8'))
    rows = None
    if args.csv:
        with open(args.csv, encoding='utf-8-sig', newline='') as stream:
            rows = list(csv.reader(stream))
    results = []
    for entry in entries:
        n = entry['stage']
        hp, cost, valid, enemies, units = load(n)
        actual_enemies = sorted([p % 5, p // 5, a, h] for p, a, h in enemies)
        holes = sorted([p % 5, p // 5] for p in set(range(25)) - valid)
        assert (hp, cost, list(units), actual_enemies, holes) == (
            entry['hp'], entry['cost'], entry['allies'], sorted(entry['enemies']), sorted(entry['holes']))
        if rows is not None:
            index = next(i for i, row in enumerate(rows) if row[0] == 'マップNo' and row[1].strip(',') == str(n))
            start = index - 2
            assert (hp, cost) == (int(rows[start+1][8]), int(rows[start+3][8]))
            assert list(units) == [name for name in rows[index][2].split(',') if name]
            expected_enemies, expected_holes = [], []
            for y in range(5):
                for x, cell in enumerate(rows[start+y][3:8]):
                    if cell == '#':
                        expected_holes.append([x, y])
                    elif cell != 'b':
                        expected_enemies.append([x, y, *map(int, cell.split('/'))])
            assert actual_enemies == sorted(expected_enemies) and holes == sorted(expected_holes)
        units = {name: values for name, values in units.items() if name not in args.exclude}
        result = dict(stage=n, **BoardSearch(valid, units).solve(hp, cost, enemies, args.seconds))
        results.append(result)
        print(json.dumps(result), flush=True)
    if not args.exclude:
        (ROOT / 'Logs').mkdir(exist_ok=True)
        (ROOT / 'Logs/movement-map-solutions.json').write_text(json.dumps(results, indent=2) + '\n', encoding='utf-8')
    if any(result['status'] != 'SOLVED' for result in results):
        raise SystemExit(1)


if __name__ == '__main__':
    main()
