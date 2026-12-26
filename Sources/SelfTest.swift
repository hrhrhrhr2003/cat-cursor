import AppKit
import QuartzCore
import simd

/// Tests that use a scripted mouse, so the real pointer is never moved.
enum SelfTest {
    /// Runs the follower without any window and checks each reaction.
    static func logic() -> Bool {
        var ok = true
        func check(_ n: String, _ b: Bool, _ note: String = "") { print(b ? "PASS" : "FAIL", n, note); ok = ok && b }
        func run(_ secs: Double, _ f: Follower, _ g: (Double, Int) -> MouseSample) -> Set<Act> { var s = Set<Act>(); for i in 0..<Int(secs * 60) { f.step(1 / 60, g(Double(i) / 60, i)); s.insert(f.anim.act) }; return s }
        func at(_ x: CGFloat, _ y: CGFloat) -> MouseSample { var m = MouseSample(); m.p = CGPoint(x: x, y: y); return m }
        func fresh() -> Follower { let f = Follower(); f.size = 0.72; f.jump(to: CGPoint(x: 500, y: 500)); _ = run(1.5, f) { _, _ in at(500, 500) }; return f }

        var f = fresh(); check("settles to idle", f.anim.act == .idle, f.anim.act.rawValue)
        let paw = projectGround(cos(f.anim.heading) * 33, sin(f.anim.heading) * 33)
        check("paws rest on the pointer", hypot(f.pos.x + CGFloat(paw.x) * 0.72 - 500, f.pos.y + CGFloat(paw.y) * 0.72 - 501) < 2)
        for (n, x, y) in [("right", 900.0, 500.0), ("left", 100, 500), ("up", 500, 900), ("down", 500, 100)] {
            f = fresh(); let s = run(0.6, f) { _, _ in at(x, y) }
            check("runs \(n)", s.contains(.run)); check("catches up \(n)", hypot(f.pos.x - x, f.pos.y - y) < 45, "gap \(Int(f.gap))")
        }
        for (n, a) in [("right", Float(0)), ("left", .pi), ("up", .pi / 2), ("down", -.pi / 2)] { for v in [60.0, 150, 400] {
            f = fresh(); _ = run(1, f) { t, _ in at(500 + CGFloat(cos(a)) * v * t, 500 + CGFloat(sin(a)) * v * t) }
            check("faces \(n) when going \(n) at \(Int(v))", abs(wrapAngle(f.anim.heading - a)) < 0.3, "\(f.anim.heading)")
        } }
        f = fresh(); var worst: Float = 0; _ = run(20, f) { t, i in   // frantic use: the springs must never fly apart
            var m = at(500 + 380 * CGFloat(sin(t * 3.1) * cos(t * 1.7)), 500 + 300 * CGFloat(sin(t * 2.3))); m.leftClicks = i % 47 == 0 ? 1 : 0; m.scroll = i % 200 < 30 ? 6 : 0
            let p = f.anim.pose; worst = max(worst, simd_length(p.head), simd_length(p.hip), simd_length(p.chest), simd_length(p.fl)); if worst.isNaN { worst = 999 }; return m }
        check("body holds together", worst < 95, "\(worst)")
        f = fresh(); for _ in 0..<40 { var m = at(900, 500); m.leftClicks = 1; f.step(0.5, m) }
        check("survives a slow computer", simd_length(f.anim.pose.head) < 95)
        f = fresh(); check("slow move walks", run(1, f) { t, _ in at(500 + 90 * t, 500) }.contains(.walk))
        f = fresh(); check("left click", run(0.1, f) { _, i in var m = at(500, 500); m.leftClicks = i == 2 ? 1 : 0; return m }.contains(.leftPaw))
        f = fresh(); check("right click", run(0.1, f) { _, i in var m = at(500, 500); m.rightClicks = i == 2 ? 1 : 0; return m }.contains(.rightPaw))
        f = fresh(); check("middle click", run(0.1, f) { _, i in var m = at(500, 500); m.otherClicks = i == 2 ? 1 : 0; return m }.contains(.bothPaws))
        f = fresh(); check("drag", run(0.5, f) { t, i in var m = at(500 + 100 * t, 500); m.left = true; m.leftClicks = i == 0 ? 1 : 0; return m }.contains(.drag))
        _ = run(1, f) { _, _ in at(550, 500) }; check("drag ends", f.anim.act == .idle, f.anim.act.rawValue)
        f = fresh(); check("scroll rolls", run(0.4, f) { _, _ in var m = at(500, 500); m.scroll = 4; return m }.contains(.roll))
        _ = run(1, f) { _, _ in at(500, 500) }; check("roll ends", f.anim.act == .idle, f.anim.act.rawValue)
        f = fresh(); check("volume talks", run(0.1, f) { _, i in var m = at(500, 500); m.volume = i == 1 ? 0.5 : nil; return m }.contains(.meow))
        f = fresh(); check("busy waits", run(0.2, f) { _, _ in var m = at(500, 500); m.busy = true; return m }.contains(.loading))
        f = fresh(); var s = run(1.6, f) { t, _ in at(500 + 35 * CGFloat(sin(t * 2 * .pi * 3)), 500) }; check("gentle shake purrs", s.contains(.purr) && !s.contains(.fall))
        f = fresh(); s = run(1.6, f) { t, _ in at(500 + 150 * CGFloat(sin(t * 2 * .pi * 4)), 500) }; check("hard shake falls", s.contains(.fall) && !s.contains(.purr))
        f = fresh(); s = run(60, f) { _, _ in at(500, 500) }; check("sits, then sleeps", s.contains(.sit) && f.anim.act == .sleep)
        check("wakes", run(0.3, f) { _, _ in at(530, 500) }.contains(.wake))
        f = fresh(); f.allowSleep = false; check("no nap when off", !run(60, f) { _, _ in at(500, 500) }.contains(.sleep))
        func cues(_ secs: Double, _ g: (Double, Int) -> MouseSample) -> [Act] { let f = fresh(); var l: [Act] = []; for i in 0..<Int(secs * 60) { f.step(1 / 60, g(Double(i) / 60, i)); if let c = f.cue { l.append(c) } }; return l }
        check("one sound per click", cues(1) { _, i in var m = at(500, 500); m.leftClicks = i == 2 ? 1 : 0; return m } == [.leftPaw])
        check("one sound per scroll", cues(1) { _, _ in var m = at(500, 500); m.scroll = 4; return m } == [.roll])
        check("one sound per volume change", cues(1) { _, i in var m = at(500, 500); m.volume = i == 1 ? 0.5 : nil; return m } == [.meow])
        check("hard shake sounds once", cues(1.6) { t, _ in at(500 + 150 * CGFloat(sin(t * 2 * .pi * 4)), 500) } == [.fall])
        check("moving and resting are silent", cues(60) { t, _ in at(500 + min(400, 300 * t), 500) }.isEmpty)
        let broken = Sounds.shared.broken(); check("every sound file plays", broken.isEmpty, broken.joined(separator: " "))
        check("dark-back tabby is pattern 8", Pattern.darkBackTabby.rawValue == 8 && Pattern.darkBackTabby.label == "Dark-back tabby")
        check("saved patterns 0 to 7 keep their numbers", Pattern.solid.rawValue == 0 && Pattern.tabby.rawValue == 1 && Pattern.hood.rawValue == 7)
        for _ in 0..<200 { let r = Style.random(); if (try? JSONDecoder().decode(Style.self, from: JSONEncoder().encode(r))) != r { check("style round trip", false) } }
        var coat = Style(); coat.pattern = .darkBackTabby; coat.fur = "E8C9A0"; coat.fur2 = "2A2118"
        check("dark-back tabby survives saving", (try? JSONDecoder().decode(Style.self, from: JSONEncoder().encode(coat))) == coat)
        f = fresh(); _ = run(0.6, f) { _, _ in at(900, 500) }; _ = run(1.5, f) { _, _ in at(900, 500) }
        check("turns back to face you", abs(wrapAngle(f.anim.heading + 0.8)) < 0.1, "\(f.anim.heading)")
        if ProcessInfo.processInfo.environment["CATCURSOR_DIR"] != nil {
            let q = Model(), was = (q.sounds, q.soundVolume, q.soundTap, q.soundVoice); q.sounds = false; q.soundVolume = 0.3; q.soundTap = false; q.soundVoice = false
            check("sound settings are remembered", { let r = Model(); return !r.sounds && r.soundVolume == 0.3 && !r.soundTap && !r.soundVoice && r.soundRoll && r.soundPurr && r.soundFall }()); (q.sounds, q.soundVolume, q.soundTap, q.soundVoice) = was
            let fresh = Model(); fresh.sounds = true; fresh.soundTap = true; fresh.soundRoll = true; fresh.soundPurr = true; fresh.soundFall = true; fresh.soundVoice = true
            check("every sound plays when the toggles are on", fresh.allows(.leftPaw) && fresh.allows(.roll) && fresh.allows(.purr) && fresh.allows(.fall) && fresh.allows(.meow))
            fresh.soundTap = false; check("a muted click stays silent", !fresh.allows(.leftPaw) && !fresh.allows(.rightPaw) && !fresh.allows(.bothPaws) && fresh.allows(.meow) && fresh.allows(.roll))
            fresh.sounds = false; check("the menu bar switch still mutes every sound", !fresh.allows(.meow) && !fresh.allows(.roll) && !fresh.allows(.leftPaw))
            fresh.sounds = true; fresh.soundTap = true; fresh.soundVoice = false
            check("a muted voice stays silent", fresh.allows(.leftPaw) && !fresh.allows(.meow))
            Sounds.shared.muted = ["voice"]; check("Sounds skips a muted category", Sounds.group("voice-cat") == "voice" && Sounds.shared.muted.contains("voice"))
            fresh.soundVoice = true
            let a = Model(); a.selected = "marmalade"; a.edit { $0.fur = "3366FF" }; a.edit { $0.name = "Blue" }
            check("editing a built-in makes one copy", a.custom.count == 1 && a.current.name == "Blue" && Style.builtins[1].fur == "F08C2E")
            a.save(); let b = Model(); check("custom style survives a restart", b.custom == a.custom && b.current == a.current)
            b.remove(b.current); check("delete falls back to Midnight", b.custom.isEmpty && b.current.id == "midnight")
        }
        // Heroes
        check("six heroes", Style.builtins.filter { $0.power != .none }.count == 6)
        let old = #"{"pattern":1,"name":"Old","accent":"E5B437","accessory":"collar","fluff":1,"outline":"FAFAF7","ears":1,"word":"MEOW!","head":1,"emoji":"🐸","pupil":"15181C","eye":"F2D24B","accessoryColor":"D8392F","animal":"cat","eyeSize":1,"outlineWidth":1,"fur2":"59626F","pupilSize":0.8,"inner":"C8A3A6","nose":true,"chub":1,"tail":1,"id":"OLD","fur":"8E97A3"}"#
        check("styles saved before heroes still open", (try? JSONDecoder().decode(Style.self, from: Data(old.utf8)))?.power == Power.none)
        check("an old tabby style still opens as tabby", (try? JSONDecoder().decode(Style.self, from: Data(old.utf8)))?.pattern == .tabby)
        for s in Style.builtins {
            let p = Powers(), hero = s.power != .none; f = fresh(); var most = 0, slow = 0.0
            func go(_ secs: Double, _ g: (Double, Int) -> MouseSample) { for i in 0..<Int(secs * 60) { f.step(1 / 60, g(Double(i) / 60, i)); let t = CACurrentMediaTime(); p.step(1 / 60, s.power, style: s, feet: f.pos, k: 0.72, act: f.anim.act, cue: f.cue, paw: f.pos); most = max(most, p.sparks(s, k: 0.72).count); slow = max(slow, CACurrentMediaTime() - t) } }
            go(3) { t, _ in at(500 + 700 * sin(t * 4), 500 + 300 * cos(t * 5)) }; let trail = most
            most = 0; go(3) { _, _ in at(500, 500) }; most = 0; go(0.4) { _, i in var m = at(500, 500); m.leftClicks = i == 2 ? 1 : 0; return m }
            check("\(s.name): trail and tap", hero ? trail > 15 && most > 3 : trail == 0 && most == 0, "trail \(trail), tap \(most), slowest \(String(format: "%.2f", slow * 1000)) ms")
            go(45) { _, _ in at(500, 500) }; check("\(s.name): nothing left while asleep", p.empty)
            _ = trail
        }
        return ok
    }

    /// Plays every reaction on screen with a scripted pointer, saving pictures of the overlay window only.
    static func run(_ o: Overlay, _ m: Model) {
        let s = NSScreen.main!.frame, c = CGPoint(x: s.midX, y: s.midY)
        o.script = { t in
            var x = MouseSample(); x.p = c
            switch t {
            case ..<1.5: x.p = CGPoint(x: c.x + 300 * cos(t * 3), y: c.y + 160 * sin(t * 3))
            case ..<3: x.leftClicks = 0; if abs(t - 2.2) < 0.009 { x.leftClicks = 1 }
            case ..<4: x.scroll = 5
            case ..<5.5: if abs(t - 4.4) < 0.009 { x.volume = 0.8 }
            case ..<7: x.p = CGPoint(x: c.x + 160 * sin(t * 25), y: c.y)
            case ..<10: break
            default: return nil
            }
            return x
        }
        o.start()
        guard let i = CommandLine.arguments.firstIndex(of: "--selftest"), CommandLine.arguments.count > i + 1 else { return }
        let dir = CommandLine.arguments[i + 1]; var n = 0
        Timer.scheduledTimer(withTimeInterval: 0.31, repeats: true) { _ in n += 1; snap(o.windowNumber, "\(dir)/f\(n).png"); if o.power.showing { snap(o.power.windowNumber, "\(dir)/p\(n).png") } }
    }

    /// Films the real window for the promo while styles are picked in it: 30 pictures a second, 8 seconds.
    static func film(_ a: App, _ dir: String) {
        a.model.selected = "midnight"; a.model.sounds = false
        var todo: [(Double, () -> Void)] = [(1.55, { a.model.selected = "voltpaw" }), (2.4, { Stage.shown?.play(.run) }), (4.4, { a.model.selected = "emberfox" }), (4.95, { a.model.selected = "frostbun" }), (5.5, { a.model.selected = "bouldor" }), (6.05, { a.model.selected = "duskclaw" }), (6.6, { a.model.selected = "novahound" })]
        DispatchQueue.main.asyncAfter(deadline: .now() + 1.5) {
            typealias Fn = @convention(c) (CGRect, UInt32, UInt32, UInt32) -> Unmanaged<CGImage>?
            let f = unsafeBitCast(dlsym(dlopen(nil, RTLD_NOW), "CGWindowListCreateImage"), to: Fn.self), id = UInt32(a.window!.windowNumber), t0 = CACurrentMediaTime(); var shots: [CGImage] = []
            Timer.scheduledTimer(withTimeInterval: 1 / 120, repeats: true) { tm in
                let t = CACurrentMediaTime() - t0
                while let n = todo.first, t >= n.0 { n.1(); todo.removeFirst() }
                while Double(shots.count) / 30 <= t, shots.count < 240 { if let i = f(.null, CGWindowListOption.optionIncludingWindow.rawValue, id, CGWindowImageOption.boundsIgnoreFraming.rawValue)?.takeRetainedValue() { shots.append(i) } else { break } }
                if shots.count >= 240 { tm.invalidate(); a.window?.orderOut(nil); DispatchQueue.concurrentPerform(iterations: shots.count) { n in autoreleasepool { try? NSBitmapImageRep(cgImage: shots[n]).representation(using: .png, properties: [.compressionFactor: 0.2])?.write(to: URL(fileURLWithPath: String(format: "%@/ui%03d.png", dir, n))) } }; NSApp.terminate(nil) }
            }
        }
    }

    /// Picture of one of this app's own windows (needs no Screen Recording permission).
    static func snap(_ id: Int, _ path: String) {
        typealias Fn = @convention(c) (CGRect, UInt32, UInt32, UInt32) -> Unmanaged<CGImage>?
        guard let f = dlsym(dlopen(nil, RTLD_NOW), "CGWindowListCreateImage") else { return }
        if let i = unsafeBitCast(f, to: Fn.self)(.null, CGWindowListOption.optionIncludingWindow.rawValue, UInt32(id), CGWindowImageOption.boundsIgnoreFraming.rawValue)?.takeRetainedValue() { Still.png(i, path) }
    }
}
