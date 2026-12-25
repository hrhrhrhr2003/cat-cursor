import AppKit
import CoreVideo
import QuartzCore

/// Vsync clock for the overlay and the Studio preview.
/// macOS 14 and later use AppKit's CADisplayLink. macOS 13 uses CVDisplayLink.
final class FrameClock: NSObject {
    /// Target frames per second. Values of 60 or more follow the display refresh rate.
    var fps: Float = 60 {
        didSet { if fps != oldValue { applyRate() } }
    }

    private var handler: ((CFTimeInterval) -> Void)?
    private var caLink: AnyObject?
    private var cvLink: CVDisplayLink?
    private var fallback: Timer?
    private var lastCV: CFTimeInterval = 0
    private var pending = false
    private let lock = NSLock()

    func start(on view: NSView, handler: @escaping (CFTimeInterval) -> Void) {
        begin(handler)
        if #available(macOS 14.0, *) {
            attachCA(view.displayLink(target: self, selector: #selector(caTick(_:))))
        } else {
            startCV()
        }
    }

    func start(on window: NSWindow, handler: @escaping (CFTimeInterval) -> Void) {
        begin(handler)
        if #available(macOS 14.0, *) {
            attachCA(window.displayLink(target: self, selector: #selector(caTick(_:))))
        } else {
            startCV()
        }
    }

    func stop() {
        if #available(macOS 14.0, *) { (caLink as? CADisplayLink)?.invalidate() }
        caLink = nil
        if let cvLink { CVDisplayLinkStop(cvLink) }
        cvLink = nil
        fallback?.invalidate(); fallback = nil
        handler = nil
        lastCV = 0
        lock.lock(); pending = false; lock.unlock()
    }

    deinit { stop() }

    private func begin(_ handler: @escaping (CFTimeInterval) -> Void) {
        stop()
        self.handler = handler
    }

    @available(macOS 14.0, *)
    private func attachCA(_ link: CADisplayLink) {
        link.add(to: .main, forMode: .common)       // .common keeps the cat alive while menus are open
        caLink = link
        applyRate()
    }

    @available(macOS 14.0, *)
    @objc private func caTick(_ link: CADisplayLink) { handler?(link.timestamp) }

    private func applyRate() {
        if #available(macOS 14.0, *), let link = caLink as? CADisplayLink {
            let want = fps
            if link.preferredFrameRateRange.preferred != want {
                link.preferredFrameRateRange = CAFrameRateRange(minimum: min(15, want), maximum: want == 60 ? 120 : want, preferred: want)
            }
        }
    }

    /// CVDisplayLink is the vsync API on macOS 13. It is deprecated in macOS 15, but this path only runs on macOS 13.
    private func startCV() {
        var link: CVDisplayLink?
        guard CVDisplayLinkCreateWithActiveCGDisplays(&link) == kCVReturnSuccess, let link else { startTimer(); return }
        cvLink = link
        let status = CVDisplayLinkSetOutputHandler(link) { [weak self] _, inNow, _, _, _ in
            self?.cvFire(inNow)
            return kCVReturnSuccess
        }
        guard status == kCVReturnSuccess, CVDisplayLinkStart(link) == kCVReturnSuccess else {
            CVDisplayLinkStop(link); cvLink = nil; startTimer(); return
        }
    }

    private func cvFire(_ stamp: UnsafePointer<CVTimeStamp>) {
        let t = Self.seconds(stamp)
        if fps > 0, fps < 60, lastCV != 0, t - lastCV < (1.0 / Double(fps)) * 0.8 { return }
        lastCV = t
        lock.lock()
        if pending { lock.unlock(); return }
        pending = true
        lock.unlock()
        DispatchQueue.main.async { [weak self] in
            guard let self else { return }
            self.lock.lock(); self.pending = false; self.lock.unlock()
            self.handler?(t)
        }
    }

    private func startTimer() {
        let t = Timer(timeInterval: 1.0 / 60.0, repeats: true) { [weak self] _ in self?.handler?(CACurrentMediaTime()) }
        fallback = t
        RunLoop.main.add(t, forMode: .common)
    }

    private static func seconds(_ stamp: UnsafePointer<CVTimeStamp>) -> CFTimeInterval {
        let t = stamp.pointee
        if t.videoTimeScale != 0 { return CFTimeInterval(t.videoTime) / CFTimeInterval(t.videoTimeScale) }
        var info = mach_timebase_info_data_t()
        mach_timebase_info(&info)
        return CFTimeInterval(t.hostTime) * CFTimeInterval(info.numer) / CFTimeInterval(info.denom) / 1_000_000_000
    }
}
