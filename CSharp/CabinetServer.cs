using System.Net;
using System.Text;
using System.Xml.Serialization;
using CabinetInfirmier.XML;

namespace CabinetInfirmier;

// Le serveur charge le cabinet depuis un fichier XML (désérialisation),
// puis expose ses informations en HTTP. Il peut aussi renvoyer la page HTML
// d'une infirmière et recevoir un cabinet sérialisé en XML (POST /cabinet)

public class CabinetServer {

    private const string Prefix = "http://localhost:8080/";
    private const string XmlPath = "./data/xml/cabinet.xml";

    private Cabinet _cabinet; 

    // Notre Constructeur par defaut 
    public CabinetServer() : this(XmlPath) { }

    
      // Construit à partir d'un chemin+filename
      // Un Cabinet est instancié par désérialisation du fichier xml
     
    public CabinetServer(string XmlPath) {
        // Désérialisation du fichier XML au démarrage via le  XMLManager
        Console.WriteLine("lecture de fichier XML");
        XMLManager<Cabinet> serializer = new XMLManager<Cabinet>();
        _cabinet = serializer.Load(XmlPath);
        Console.WriteLine("Cabinet chargé : " + _cabinet._NomC +
                          " (" + _cabinet._Patients.listePatient.Count + " patients)");
    }

    // Démarre le serveur HTTP sur l'adresse prévue et attend les requêtes en boucle.
    // Chaque requête reçue est envoyée à HandleRequest dans une tâche séparée pour ne pas bloquer l'écoute. 
    public async Task Start() {
        HttpListener listener = new HttpListener();
        listener.Prefixes.Add(Prefix);
        listener.Start();
        Console.WriteLine("Serveur démarré sur " + Prefix);
        while (true) {
            HttpListenerContext context = await listener.GetContextAsync();
            _ = Task.Run(() => HandleRequest(context)); 
        }
    }

    // Traite chaque requete reçue par le serveur selon l'adresse demandee (path)
    // et renvoie la reponse (texte XML HTML ou CSS) en gerant les erreurs 404 et 500 
     
    private async Task HandleRequest(HttpListenerContext context) {
        HttpListenerRequest req = context.Request;
        HttpListenerResponse res = context.Response;
        string path = req.Url!.AbsolutePath;

        Console.WriteLine(req.HttpMethod + " " + path);

        try {
            string body;
            string contentType = "text/plain; charset=utf-8";

            switch (path) {

                case "/nom":
                    body = _cabinet._NomC;
                    break;

                case "/infirmiers/nombre":
                    body = _cabinet._Infirmiers.listeInfirmier.Count.ToString();
                    break;

                case "/patients/nombre":
                    body = _cabinet._Patients.listePatient.Count.ToString();
                    break;

                case "/cabinet/xml": {
                    contentType = "application/xml";
                    var xml = new XmlSerializer(typeof(Cabinet));
                    using var writer = new StringWriter();
                    xml.Serialize(writer, _cabinet);
                    body = writer.ToString();
                    break;
                }
                case string p when p.StartsWith("/infirmiere/"): {
                    string id = p.Substring("/infirmiere/".Length);
                    string htmlPath = "./data/html/infirmiere_" + id + ".html";
                    XMLUtils.XslTransform(XmlPath, "./data/xslt/cabinet.xsl", htmlPath, "destinedId", id);
                    contentType = "text/html; charset=utf-8";
                    body = File.ReadAllText(htmlPath);
                    break;
                }

                case "/cabinet" when req.HttpMethod == "POST": {
                    using var reader = new StreamReader(req.InputStream, req.ContentEncoding);
                    string raw = await reader.ReadToEndAsync();

                    Cabinet recu;
                    using var stringReader = new StringReader(raw);
                    var xml = new XmlSerializer(typeof(Cabinet));
                    recu = (Cabinet)xml.Deserialize(stringReader)!;

                    XMLManager<Cabinet> manager = new XMLManager<Cabinet>();
                    manager.Save(XmlPath, recu);
                    _cabinet = recu;

                    body = "OK - cabinet '" + recu._NomC + "' reçu ("
                           + recu._Patients.listePatient.Count + " patients)";
                    break;
                }

                
                // Amélioration 1:  page d'accueil , avant localhost:8080 tout court donnait une 404
                // on liste les infirmières du cabinet avec un lien vers leur page
                case "/": {
                    contentType = "text/html; charset=utf-8";
                    body = "<html lang='fr'><head><meta charset='UTF-8'/>"
                           + "<title>" + _cabinet._NomC + "</title>"
                           + "<link rel='stylesheet' type='text/css' href='/css/cabinet.css'/>"
                           + "</head><body>"
                           + "<h1>" + _cabinet._NomC + "</h1>"
                           + "<p>Choisissez une infirmière :</p><ul>";
                    foreach (Cabinet.Infirmier inf in _cabinet._Infirmiers.listeInfirmier) {
                        body += "<li><a href='/infirmiere/" + inf._IdI + "'>"
                                + inf._PrenomI + " " + inf._NomI + "</a></li>";
                    }
                    body += "</ul><p>Autres adresses : <a href='/nom'>/nom</a>, "
                            + "<a href='/patients/nombre'>/patients/nombre</a></p>"
                            + "</body></html>";
                    break;
                }
                
                // Amélioration 2 : la feuille de style. La page de l'infirmière demande
                // css/cabinet.css, sans ce case le serveur répondait 404 et la page s'affichait sans style
                case string c when c.StartsWith("/css/"): {
                    contentType = "text/css; charset=utf-8";
                    body = File.ReadAllText("./data" + c);
                    break;
                }
                
                // par défaut génère une erreur car reception d'une mauvaise requete
                default:
                    res.StatusCode = 404;
                    body = "Ressource inconnue : " + path;
                    break;
            }

            byte[] buffer = Encoding.UTF8.GetBytes(body);
            res.ContentType = contentType;
            await res.OutputStream.WriteAsync(buffer, 0, buffer.Length);
        }
        catch (Exception e) {
            res.StatusCode = 500;
            byte[] buffer = Encoding.UTF8.GetBytes("Erreur serveur : " + e.Message);
            await res.OutputStream.WriteAsync(buffer, 0, buffer.Length);
        }
        finally {
            res.Close();
        }
    }
}