import AppKit

let args = CommandLine.arguments
if args.count == 3, args[1] == "--updated", let parent = Int32(args[2]), parent > 0 {
    for _ in 0..<150 {
        if kill(parent, 0) != 0 { break }
        Thread.sleep(forTimeInterval: 0.1)
    }
}
let application = NSApplication.shared
let delegate = AppDelegate()
application.delegate = delegate
application.run()
