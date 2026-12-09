using System.Xml;

namespace CabinetInfirmier.XML;

public class CabinetDOM
{
    private XmlDocument doc;
    private XmlNode root;
    private XmlNamespaceManager nsmgr;

    public CabinetDOM(String filename)
    {
        doc = new XmlDocument();
        doc.Load(filename);
        // get the root
        root = doc.DocumentElement;
        // nsmgr
        nsmgr = new XmlNamespaceManager(doc.NameTable);
        nsmgr.AddNamespace(root.Prefix, root.NamespaceURI);
    }

    public String GetNSPrefix()
    {
        return root.Prefix;
    }

    public String GetNSURI()
    {
        return root.NamespaceURI;
    }

    // XPath : il faut toujours donner un préfixe associé à l'URI, même si le document n'est pas préfixé
    public XmlNodeList GetXPath(String expression, String nsPrefix, String nsURI)
    {
        nsmgr.AddNamespace(nsPrefix, nsURI);
        return root.SelectNodes(expression, nsmgr);
    }

    // les Vérifications 

    // nombre de balises qui s'appellent nomBalise (ex : "infirmier", "patient")
    public int Count(String nomBalise)
    {
        XmlElement rootElt = (XmlElement)root;
        XmlNodeList liste = rootElt.GetElementsByTagName(nomBalise);
        return liste.Count;
    }

    // vrai si chaque nomParent a une adresse avec rue, code postal et ville
    // ex : HasAdresse("cabinet") ou HasAdresse("patient")
    public bool HasAdresse(String nomParent)
    {
        String expression = "//cb:" + nomParent + "/cb:adresse[cb:rue and cb:codePostal and cb:ville]";
        XmlNodeList adresses = GetXPath(expression, "cb", GetNSURI());
        // on compte les parents avec XPath aussi (GetElementsByTagName ne compte pas la racine)
        XmlNodeList parents = GetXPath("//cb:" + nomParent, "cb", GetNSURI());
        return adresses.Count == parents.Count;
    }

    // vérifie le numéro de sécu d'un patient avec son sexe, sa date de naissance et sa clé
    public bool IsNumeroValide(XmlNode patient)
    {
        // le numéro du patient est un fils direct de patient (l'adresse a aussi un numéro), on utilise XPath
        nsmgr.AddNamespace("cb", GetNSURI());
        String numero = patient.SelectSingleNode("cb:numéro", nsmgr).InnerText;
        String sexe = patient.SelectSingleNode("cb:sexe", nsmgr).InnerText;
        String naissance = patient.SelectSingleNode("cb:naissance", nsmgr).InnerText; // aaaa-mm-jj

        // 15 caractères : 13 chiffres puis la clé de 2 chiffres (le XSD a déjà vérifié que ce sont des chiffres)
        if (numero.Length != 15)
            return false;
        // 1er chiffre : 1 pour un homme, 2 pour une femme
        if (sexe == "M" && numero[0] != '1')
            return false;
        if (sexe == "F" && numero[0] != '2')
            return false;
        // chiffres 2 et 3 : l'année, chiffres 4 et 5 : le mois
        if (numero.Substring(1, 2) != naissance.Substring(2, 2))
            return false;
        if (numero.Substring(3, 2) != naissance.Substring(5, 2))
            return false;
        // la clé vaut 97 - (les 13 premiers chiffres modulo 97)
        long debut = Convert.ToInt64(numero.Substring(0, 13));
        long cle = Convert.ToInt64(numero.Substring(13, 2));
        return cle == 97 - debut % 97;
    }

    // pareil, mais on donne le nom du patient
    public bool IsNumeroValide(String nomPatient)
    {
        XmlNodeList patients = GetXPath("//cb:patient[cb:nom='" + nomPatient + "']", "cb", GetNSURI());
        if (patients.Count == 0)
            return false;
        return IsNumeroValide(patients.Item(0));
    }

    // vrai si tous les numéros de sécu sont valides (on affiche ceux qui ne le sont pas)
    public bool AreTousNumerosValides()
    {
        bool tousValides = true;
        XmlElement rootElt = (XmlElement)root;
        XmlNodeList patients = rootElt.GetElementsByTagName("patient");
        foreach (XmlNode patient in patients)
        {
            if (!IsNumeroValide(patient))
            {
                Console.WriteLine("  -> numéro invalide pour " + patient.SelectSingleNode("cb:nom", nsmgr).InnerText);
                tousValides = false;
            }
        }

        return tousValides;
    }

    // Modifications 

    // crée un élément qui contient du texte ex : <nom>Jean</nom>
    private XmlElement MakeElement(String nom, String texte)
    {
        XmlElement elt = doc.CreateElement(root.Prefix, nom, root.NamespaceURI);
        elt.AppendChild(doc.CreateTextNode(texte));
        return elt;
    }

    // l'id est le plus grand id connu + 1, la photo s'appelle prenom.png
    public void AddInfirmier(String nom, String prenom)
    {
        XmlElement rootElt = (XmlElement)root;
        int idMax = 0;
        XmlNodeList infirmiers = rootElt.GetElementsByTagName("infirmier");
        foreach (XmlNode infirmier in infirmiers)
        {
            int idExistant = Convert.ToInt32(((XmlElement)infirmier).GetAttribute("id"));
            if (idExistant > idMax)
                idMax = idExistant;
        }

        // nouvel id sur 3 chiffres 
        int nouvelId = idMax + 1;
        String id = nouvelId.ToString();
        if (nouvelId < 10)
            id = "00" + nouvelId;
        else if (nouvelId < 100)
            id = "0" + nouvelId;

        XmlElement nouvelInfirmier = doc.CreateElement(root.Prefix, "infirmier", root.NamespaceURI);
        nouvelInfirmier.SetAttribute("id", id);
        nouvelInfirmier.AppendChild(MakeElement("nom", nom));
        nouvelInfirmier.AppendChild(MakeElement("prénom", prenom));
        nouvelInfirmier.AppendChild(MakeElement("photo", prenom + ".png"));
        rootElt.GetElementsByTagName("infirmiers").Item(0).AppendChild(nouvelInfirmier);
    }

    // un patient qu'on vient de créer n'a pas de visite ; etage et numero peuvent être null
    public void AddPatient(String nom, String prenom, String sexe, String naissance, String numeroSecu,
        String etage, String numero, String rue, String codePostal, String ville)
    {
        XmlElement rootElt = (XmlElement)root;
        XmlElement adresse = doc.CreateElement(root.Prefix, "adresse", root.NamespaceURI);
        if (etage != null)
            adresse.AppendChild(MakeElement("étage", etage));
        if (numero != null)
            adresse.AppendChild(MakeElement("numéro", numero));
        adresse.AppendChild(MakeElement("rue", rue));
        adresse.AppendChild(MakeElement("codePostal", codePostal));
        adresse.AppendChild(MakeElement("ville", ville));

        XmlElement patient = doc.CreateElement(root.Prefix, "patient", root.NamespaceURI);
        patient.AppendChild(MakeElement("nom", nom));
        patient.AppendChild(MakeElement("prénom", prenom));
        patient.AppendChild(MakeElement("sexe", sexe));
        patient.AppendChild(MakeElement("naissance", naissance));
        patient.AppendChild(MakeElement("numéro", numeroSecu));
        patient.AppendChild(adresse);
        rootElt.GetElementsByTagName("patients").Item(0).AppendChild(patient);
    }

    // ajoute une visite (avec un acte) à un patient, la visite est affectée à un infirmier
    public void AddVisite(String nomPatient, String date, String intervenant,
        String id, String type, String cle, String coef)
    {
        XmlNodeList patients = GetXPath("//cb:patient[cb:nom='" + nomPatient + "']", "cb", GetNSURI());
        XmlNode patient = patients.Item(0);

        XmlElement acte = doc.CreateElement(root.Prefix, "acte", root.NamespaceURI);
        acte.SetAttribute("id", id);
        acte.SetAttribute("type", type);
        acte.SetAttribute("cle", cle);
        acte.SetAttribute("coef", coef);

        XmlElement visite = doc.CreateElement(root.Prefix, "visite", root.NamespaceURI);
        visite.SetAttribute("date", date);
        visite.SetAttribute("intervenant", intervenant);
        visite.AppendChild(acte);
        patient.AppendChild(visite);
    }

    // enregistre le document modifié dans un nouveau fichier (pour ne pas écraser cabinet.xml)
    public void Save(String filename)
    {
        doc.Save(filename);
    }
}