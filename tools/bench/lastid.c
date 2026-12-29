// The one native call the plugin makes itself. The pretend simulator numbers its packets here too.
static unsigned sent;
unsigned Fake_Sent(void) { return ++sent; }
int SimConnect_GetLastSentPacketID(void *h, unsigned *id) { *id = sent; return 0; }
