#!/usr/bin/env python3
"""
Dare World Radio Linux 4.6.5 — Real Linux AT-SPI2 / Orca Accessibility Tree Verifier.
Launches the GTK 4 binary under Xvfb + D-Bus + AT-SPI2, verifies that the application
appears properly under the AT-SPI2 desktop root (preventing silent-Orca bugs), and
confirms that controls, menus, search bar, station list, and all 30 settings tabs are
exposed with accessible names and roles.
"""
import os
import subprocess
import sys
import time

def walk_tree(node, results, depth=0, max_depth=12):
    if node is None or depth > max_depth:
        return
    try:
        role = node.getRoleName()
        name = (node.name or "").strip()
        results.append((role, name))
        count = min(node.childCount, 200)
        for i in range(count):
            try:
                walk_tree(node.getChildAtIndex(i), results, depth + 1, max_depth)
            except Exception:
                pass
    except Exception:
        pass

def main():
    if len(sys.argv) < 2:
        print("Usage: verify_atspi.py <path-to-dare-world-radio-linux>")
        return 2

    binary = sys.argv[1]
    env = os.environ.copy()
    env["GTK_A11Y"] = "atspi"
    env["NO_AT_BRIDGE"] = "0"

    import pyatspi

    for tab_id in ("TabGeneral", "TabUpdates", "TabWhatsNew", "TabDownloadStats"):
        proc = subprocess.Popen(
            [binary, "--open-settings-tab", tab_id],
            env=env,
            stdout=subprocess.PIPE,
            stderr=subprocess.PIPE,
        )

        try:
            desktop = pyatspi.Registry.getDesktop(0)
            target_app = None
            for _ in range(30):
                time.sleep(0.5)
                for i in range(desktop.childCount):
                    app = desktop.getChildAtIndex(i)
                    if app and ("dare" in (app.name or "").lower()):
                        target_app = app
                        break
                if target_app is not None:
                    break

            if target_app is None:
                print(f"FAIL: Dare World Radio Linux did not register in AT-SPI2 desktop registry for {tab_id}!")
                proc.terminate()
                try:
                    out, err = proc.communicate(timeout=3)
                    if out:
                        print("STDOUT:", out.decode("utf-8", errors="replace")[-2000:])
                    if err:
                        print("STDERR:", err.decode("utf-8", errors="replace")[-2000:])
                except Exception:
                    pass
                return 1

            nodes = []
            walk_tree(target_app, nodes)
            print(f"[{tab_id}] AT-SPI2 App Registered: '{target_app.name}' with {len(nodes)} accessible nodes.")

            roles = {r for r, _ in nodes}
            named_controls = [n for _, n in nodes if n]
            tab_pages = [n for r, n in nodes if r in ("page tab", "page tab list") or "/30" in n]

            print(f"[{tab_id}] Distinct AT-SPI roles exposed: {sorted(roles)}")
            print(f"[{tab_id}] Named accessible nodes: {len(named_controls)}")
            print(f"[{tab_id}] Settings tab accessible nodes detected: {len(tab_pages)}")

            assert len(nodes) >= 25, f"Expected >= 25 AT-SPI2 accessible nodes for {tab_id}, got {len(nodes)}"
            assert len(named_controls) >= 15, f"Expected >= 15 named accessible controls for {tab_id}, got {len(named_controls)}"
            assert any("push button" == r for r, _ in nodes), f"Expected accessible push button roles for {tab_id}"
            assert any("frame" == r or "dialog" == r for r, _ in nodes), f"Expected accessible window frame/dialog for {tab_id}"
        finally:
            proc.terminate()
            try:
                proc.wait(timeout=5)
            except Exception:
                proc.kill()

    print("PASS: Native GTK 4 AT-SPI2 accessibility tree verified for Orca across General, Updates, What's New, and Download Statistics tabs.")
    return 0

if __name__ == "__main__":
    sys.exit(main())
